using System;
using System.Collections;
using UnityEngine;

// Frames the board for the current screen: the 2D camera is sized and moved so the board
// fits the space the UI leaves free (below the HUD in game, between logo and buttons in the menu).
public class CameraManager : MonoBehaviour
{
    // Visible board in world units: 10 x 16 cells centred on whole numbers.
    private static readonly Rect Board = new Rect(-0.5f, -0.5f, 10f, 16f);
    private const float SideMargin = 0.6f;   // world units left/right of the board
    private const float BandMargin = 0.4f;   // world units above/below the board
    private const float ZoomSeconds = 0.8f;

    // AR shows the previews in the world: next above the board, hold to its upper left.
    private static readonly Vector3 WorldNextPoint = new Vector3(4.5f, 18f, 0f);
    private static readonly Vector3 WorldHoldPoint = new Vector3(-2.5f, 16.5f, 0f);

    public Camera main;

    [HideInInspector]
    public CameraShake shaker;

    private Coroutine zoom;
    private bool framedForGame;
    private bool framed;

    void Awake()
    {
        shaker = main.gameObject.GetComponent<CameraShake>();
    }

    public void ZoomIn()
    {
        if (!main.orthographic)
        {
            StartGamePlayNow();
            return;
        }

        framedForGame = true;
        Frame(Managers.UI.FreeViewportBand(true), out float size, out Vector3 position);
        MoveTo(size, position, StartGamePlayNow);
    }

    public void ZoomOut()
    {
        if (!main.orthographic)
            return;

        framedForGame = false;
        Frame(Managers.UI.FreeViewportBand(false), out float size, out Vector3 position);
        MoveTo(size, position, null);
    }

    // Re-frame at once if the screen or UI layout changes (first layout pass, rotation, resizing).
    // Only the size is compared, so camera shake (which moves the position) is left alone.
    void LateUpdate()
    {
        if (!main.orthographic || zoom != null || !framed)
            return;

        Frame(Managers.UI.FreeViewportBand(framedForGame), out float size, out Vector3 position);
        if (Mathf.Abs(main.orthographicSize - size) < 0.01f)
            return;

        main.orthographicSize = size;
        main.transform.position = position;
        Managers.Spawner.PlacePreview();
    }

    // World point and scale for a preview (next or held shape) so it sits inside its HUD frame.
    public Vector3 PreviewPoint(PreviewSlot slot, float maxScale, out float scale)
    {
        scale = maxScale;
        InGameUI hud = Managers.UI.inGameUI;
        Rect? frame = hud.FrameViewportRect(slot == PreviewSlot.Next ? hud.nextFrame : hud.holdFrame);
        if (!main.orthographic || frame == null)
            return slot == PreviewSlot.Next ? WorldNextPoint : WorldHoldPoint;

        // Use the in-game framing even while the camera is still zooming.
        Frame(Managers.UI.FreeViewportBand(true), out float size, out Vector3 position);
        Rect v = frame.Value;
        float worldWidth = v.width * 2f * size * main.aspect;
        float worldHeight = v.height * 2f * size;

        // Room for the widest shape (4 cells) and two rows.
        scale = Mathf.Min(maxScale, worldWidth / 4.6f, worldHeight / 2.6f);
        return new Vector3(
            position.x + (v.center.x - 0.5f) * 2f * size * main.aspect,
            position.y + (v.center.y - 0.5f) * 2f * size,
            0f);
    }

    // Size and position that fit the board into the viewport band [min, max] (0 = bottom, 1 = top).
    private void Frame(Vector2 band, out float size, out Vector3 position)
    {
        float bandHeight = Mathf.Max(0.2f, band.y - band.x);
        float fitHeight = (Board.height + 2f * BandMargin) / (2f * bandHeight);
        float fitWidth = (Board.width + 2f * SideMargin) / (2f * main.aspect);
        size = Mathf.Max(fitHeight, fitWidth);

        float bandCentre = (band.x + band.y) * 0.5f;
        position = new Vector3(Board.center.x, Board.center.y - (bandCentre - 0.5f) * 2f * size,
                               main.transform.position.z);
    }

    private void MoveTo(float size, Vector3 position, Action onDone)
    {
        if (zoom != null)
            StopCoroutine(zoom);

        bool alreadyThere = Mathf.Abs(main.orthographicSize - size) < 0.01f &&
                            (main.transform.position - position).sqrMagnitude < 0.0001f;
        if (alreadyThere)
        {
            framed = true;
            onDone?.Invoke();
            return;
        }

        zoom = StartCoroutine(Animate(size, position, onDone));
    }

    private IEnumerator Animate(float size, Vector3 position, Action onDone)
    {
        float startSize = main.orthographicSize;
        Vector3 startPosition = main.transform.position;

        for (float t = 0f; t < ZoomSeconds; t += Time.unscaledDeltaTime)
        {
            float k = SimpleTween.EaseOutCubic(t / ZoomSeconds);
            main.orthographicSize = Mathf.LerpUnclamped(startSize, size, k);
            main.transform.position = Vector3.LerpUnclamped(startPosition, position, k);
            yield return null;
        }

        main.orthographicSize = size;
        main.transform.position = position;
        framed = true;
        zoom = null;
        onDone?.Invoke();
    }

    private void StartGamePlayNow()
    {
        if (Managers.Game.isGameActive)
            return;

        if (GameModes.Current == GameMode.Puzzle && BlockPuzzle.Current != null)
            BlockPuzzle.Current.Begin();
        else
            Managers.Spawner.Spawn();
        Managers.Game.isGameActive = true;
    }
}
