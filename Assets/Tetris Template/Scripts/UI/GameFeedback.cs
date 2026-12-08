using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Visual feedback for clearing lines: a particle burst on each cleared row, the points
// floating up from the board, and a big pop-up message for combos, 4-line clears and level ups.
public class GameFeedback : MonoBehaviour
{
    public static GameFeedback Current { get; private set; }

    [Tooltip("Floating \"+points\" text.")]
    public TMP_Text scorePopup;
    [Tooltip("Big centred message (combo, 4 lines, level up).")]
    public TMP_Text announcer;
    [Tooltip("World-space burst played along each cleared row.")]
    public ParticleSystem lineBurst;
    public int particlesPerRow = 40;

    private const float FloatDistance = 160f;                         // how far "+points" rises
    private static readonly Vector2 EdgeMargin = new Vector2(160f, 260f); // keeps it clear of the HUD bar

    private Coroutine popupRoutine;
    private Coroutine announceRoutine;

    void OnEnable()
    {
        Current = this;
        if (scorePopup != null)
            scorePopup.gameObject.SetActive(false);
        if (announcer != null)
            announcer.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        if (Current == this)
            Current = null;
    }

    // Sparks in each cleared block's own colour.
    public void BurstBlocks(List<(Vector3 position, Color color)> blocks)
    {
        if (lineBurst == null || blocks.Count == 0)
            return;

        int perBlock = Mathf.Max(1, particlesPerRow / 10);
        var emit = new ParticleSystem.EmitParams();
        foreach ((Vector3 position, Color color) in blocks)
        {
            emit.startColor = Color.Lerp(color, Color.white, 0.35f);
            for (int i = 0; i < perBlock; i++)
            {
                emit.position = new Vector3(position.x, position.y, -0.6f) + (Vector3)(Random.insideUnitCircle * 0.35f);
                Vector2 dir = new Vector2(Random.Range(-1f, 1f), Random.Range(0.2f, 1.2f)).normalized;
                emit.velocity = (Vector3)(dir * Random.Range(2.5f, 6f));
                lineBurst.Emit(emit, 1);
            }
        }
    }

    // Shows "+points" rising from the given board row.
    public void ShowPoints(int points, float boardY)
    {
        if (scorePopup == null)
            return;

        scorePopup.text = "+" + points;
        RectTransform rect = scorePopup.rectTransform;
        rect.anchoredPosition = BoardToCanvas(new Vector3(4.5f, boardY, -1f));
        Restart(ref popupRoutine, FloatUp(scorePopup));
    }

    public void Announce(string message)
    {
        if (announcer == null || string.IsNullOrEmpty(message))
            return;

        announcer.text = message;
        Restart(ref announceRoutine, Pop(announcer));
    }

    private void Restart(ref Coroutine routine, IEnumerator animation)
    {
        if (routine != null)
            StopCoroutine(routine);
        routine = StartCoroutine(animation);
    }

    private IEnumerator FloatUp(TMP_Text text)
    {
        const float Duration = 0.9f;
        RectTransform rect = text.rectTransform;
        Vector2 start = rect.anchoredPosition;
        text.gameObject.SetActive(true);

        for (float t = 0f; t < Duration; t += Time.unscaledDeltaTime)
        {
            float k = t / Duration;
            rect.anchoredPosition = start + Vector2.up * (FloatDistance * SimpleTween.EaseOutCubic(k));
            rect.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(0.6f, 1.15f, k / 0.15f) : Mathf.Lerp(1.15f, 1f, (k - 0.15f) / 0.2f));
            text.alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            yield return null;
        }
        text.gameObject.SetActive(false);
    }

    private IEnumerator Pop(TMP_Text text)
    {
        RectTransform rect = text.rectTransform;
        text.gameObject.SetActive(true);
        text.alpha = 1f;

        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.25f;
            rect.localScale = Vector3.one * (k < 0.6f ? Mathf.Lerp(0.4f, 1.12f, k / 0.6f) : Mathf.Lerp(1.12f, 1f, (k - 0.6f) / 0.4f));
            yield return null;
        }
        rect.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(0.9f);

        for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            text.alpha = 1f - t / 0.3f;
            yield return null;
        }
        text.gameObject.SetActive(false);
    }

    // Board point -> anchored position in this (full-screen) container.
    private Vector2 BoardToCanvas(Vector3 world)
    {
        Camera worldCamera = Managers.Cam.main;
        var area = (RectTransform)transform;
        if (worldCamera == null)
            return Vector2.zero;

        Vector3 screen = worldCamera.WorldToScreenPoint(world);
        if (screen.z < 0f)
            return Vector2.zero;

        Canvas canvas = GetComponentInParent<Canvas>().rootCanvas;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, uiCamera, out Vector2 local);

        // In AR the cleared rows can be off screen: keep the text visible.
        Rect r = area.rect;
        return new Vector2(
            Mathf.Clamp(local.x, r.xMin + EdgeMargin.x, r.xMax - EdgeMargin.x),
            Mathf.Clamp(local.y, r.yMin + EdgeMargin.y, r.yMax - EdgeMargin.y - FloatDistance));
    }
}
