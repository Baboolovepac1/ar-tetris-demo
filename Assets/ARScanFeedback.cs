using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Scanning guidance in AR, driving UI objects that live in the scene: a hint until a surface
// is found, a "surface found" pop-up, a glow on each new plane and a confirmation on placement.
public class ARScanFeedback : MonoBehaviour
{
    private const float ToastHoldSeconds = 1.6f;

    [Header("Scene objects")]
    public ARPlaneManager planeManager;
    public GameObject hintPanel;
    public TMP_Text hintLabel;
    public RectTransform toast;
    public TMP_Text toastLabel;
    public Image toastBackground;

    [Header("Look")]
    [Tooltip("Plane overlay material; replaces the default orange debug look.")]
    public Material planeMaterial;
    public Color planeColor = new Color(0.22f, 0.74f, 0.97f, 0.28f);
    public Color planeOutlineColor = new Color(0.22f, 0.74f, 0.97f, 1f);
    public Color flashColor = Color.white;

    private Coroutine toastRoutine;
    private float toastAlpha;
    private bool surfaceFound;
    private bool boardPlaced;
    private bool aimReady;
    private string displayedHint;

    void OnEnable()
    {
        Localization.Changed += RefreshHint;
        if (planeManager != null)
            planeManager.trackablesChanged.AddListener(OnPlanesChanged);
    }

    void OnDisable()
    {
        Localization.Changed -= RefreshHint;
        if (planeManager != null)
            planeManager.trackablesChanged.RemoveListener(OnPlanesChanged);
    }

    void Start()
    {
        if (toastBackground != null)
            toastAlpha = toastBackground.color.a;
        if (toast != null)
            toast.gameObject.SetActive(false);
        RefreshHint();
    }

    void Update()
    {
        if (hintLabel == null || !hintLabel.gameObject.activeInHierarchy)
            return;

        // Tracking reasons can change even while ARSession.state stays the same.
        RefreshHint();
        // Gentle breathing while scanning, so the hint reads as "in progress".
        hintLabel.alpha = displayedHint == "ar.scan" ? 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 3f) : 1f;
    }

    public void SetAimReady(bool ready) => aimReady = ready;

    public void OnBoardPlaced()
    {
        boardPlaced = true;
        RefreshHint();
        ShowToast(Localization.Get("ar.placed"));
    }

    private void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> args)
    {
        if (boardPlaced)
            return;

        foreach (ARPlane plane in args.added)
            Highlight(plane);

        if (!surfaceFound && args.added.Count > 0)
        {
            surfaceFound = true;
            RefreshHint();
            ShowToast(Localization.Get("ar.found"));

            if (Managers.Audio != null)
                Managers.Audio.PlayLineClearSound();
        }
    }

    private void Highlight(ARPlane plane)
    {
        if (plane.TryGetComponent(out LineRenderer line))
            line.startColor = line.endColor = planeOutlineColor;

        if (planeMaterial != null && plane.TryGetComponent(out MeshRenderer meshRenderer))
        {
            meshRenderer.sharedMaterial = planeMaterial;
            StartCoroutine(FlashPlane(meshRenderer));
        }
    }

    // Flashes white, then settles on the plane colour.
    private IEnumerator FlashPlane(MeshRenderer meshRenderer)
    {
        Material material = meshRenderer.material; // own instance per plane
        const float duration = 0.8f;

        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            if (meshRenderer == null)
                yield break;

            float k = t / duration;
            Color colour = Color.Lerp(flashColor, planeColor, k);
            colour.a = Mathf.Lerp(0.75f, planeColor.a, k * k);
            material.color = colour;
            yield return null;
        }

        if (meshRenderer != null)
            material.color = planeColor;
    }

    private void RefreshHint()
    {
        if (hintLabel == null)
            return;

        if (hintPanel != null)
            hintPanel.SetActive(!boardPlaced);
        if (boardPlaced)
            return;

        displayedHint = HintKey();
        string message = Localization.Get(displayedHint);
        if (hintLabel.text != message)
            hintLabel.text = message;
    }

    private string HintKey()
    {
        if (Application.isEditor && ARSession.state != ARSessionState.SessionTracking)
            return "ar.editor";
        bool hasSurface = planeManager != null && planeManager.trackables.count > 0;
        return ARSession.state switch
        {
            ARSessionState.Unsupported => "ar.unsupported",
            ARSessionState.NeedsInstall => "ar.install",
            ARSessionState.Installing => "ar.installing",
            ARSessionState.SessionTracking => aimReady ? "ar.ready" : hasSurface ? "ar.aim" : "ar.scan",
            ARSessionState.SessionInitializing => ARSession.notTrackingReason switch
            {
                NotTrackingReason.InsufficientLight => "ar.light",
                NotTrackingReason.InsufficientFeatures => "ar.texture",
                NotTrackingReason.ExcessiveMotion => "ar.slow",
                NotTrackingReason.CameraUnavailable => "ar.camera",
                _ => "ar.initializing",
            },
            _ => "ar.initializing",
        };
    }

    private void ShowToast(string message)
    {
        if (toast == null || toastLabel == null)
            return;

        if (toastRoutine != null)
            StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(AnimateToast(message));
    }

    private IEnumerator AnimateToast(string message)
    {
        toast.gameObject.SetActive(true);
        toastLabel.text = message;

        // Pop in with a small overshoot.
        const float popIn = 0.35f;
        for (float t = 0f; t < popIn; t += Time.unscaledDeltaTime)
        {
            float k = t / popIn;
            float scale = k < 0.7f ? Mathf.Lerp(0.5f, 1.08f, k / 0.7f) : Mathf.Lerp(1.08f, 1f, (k - 0.7f) / 0.3f);
            toast.localScale = Vector3.one * scale;
            SetToastAlpha(Mathf.Clamp01(k * 2f));
            yield return null;
        }
        toast.localScale = Vector3.one;
        SetToastAlpha(1f);

        yield return new WaitForSecondsRealtime(ToastHoldSeconds);

        const float fadeOut = 0.4f;
        for (float t = 0f; t < fadeOut; t += Time.unscaledDeltaTime)
        {
            SetToastAlpha(1f - t / fadeOut);
            yield return null;
        }

        toast.gameObject.SetActive(false);
        toastRoutine = null;
    }

    private void SetToastAlpha(float alpha)
    {
        toastLabel.alpha = alpha;
        if (toastBackground != null)
        {
            Color background = toastBackground.color;
            background.a = toastAlpha * alpha;
            toastBackground.color = background;
        }
    }
}
