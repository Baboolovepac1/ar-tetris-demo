using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Small touches on the board itself: landing flash, rotate pulse, hard drop trails,
// a frame and grid tint that follow the level, and a red warning when the stack gets high.
public class BoardEffects : MonoBehaviour
{
    public static BoardEffects Current { get; private set; }

    private const float LockSeconds = 0.16f;
    private const float PulseSeconds = 0.12f;
    private const float TrailSeconds = 0.25f;
    private const float LevelBlend = 0.12f;      // how much of the level colour tints the grid

    [Tooltip("One per column a shape can cover.")]
    public LineRenderer[] trails;
    public LineRenderer frame;
    public LineRenderer frameGlow;
    [Tooltip("Covers the top rows; pulses red when the stack is high.")]
    public SpriteRenderer danger;
    [Tooltip("Warn once a landed block reaches this row.")]
    public int dangerRow = 12;
    [Tooltip("Parent of the board cell sprites.")]
    public Transform grid;
    [Tooltip("Frame colour per level; repeats after the last one.")]
    public Color[] levelColors =
    {
        new Color(0.22f, 0.74f, 0.97f), new Color(0.55f, 0.36f, 0.96f), new Color(0.13f, 0.77f, 0.37f),
        new Color(0.96f, 0.62f, 0.04f), new Color(0.93f, 0.29f, 0.60f), new Color(0.94f, 0.27f, 0.27f),
    };

    private readonly Dictionary<Transform, Vector3> baseScales = new Dictionary<Transform, Vector3>();
    private readonly List<Coroutine> trailRoutines = new List<Coroutine>();
    private SpriteRenderer[] cells;
    private Color cellColor;
    private Color frameColor;
    private float frameGlowAlpha;
    private Vector3[] frameCorners;
    private RectInt shownArea; // empty = the whole board

    void OnEnable()
    {
        Current = this;
    }

    void OnDisable()
    {
        if (Current == this)
            Current = null;
    }

    void Start()
    {
        cells = grid != null ? grid.GetComponentsInChildren<SpriteRenderer>(true) : new SpriteRenderer[0];
        cellColor = cells.Length > 0 ? cells[0].color : Color.white;
        frameColor = levelColors[0];
        if (frameGlow != null)
            frameGlowAlpha = frameGlow.startColor.a;
        if (frame != null && frame.positionCount == 4)
        {
            frameCorners = new Vector3[4];
            frame.GetPositions(frameCorners);
        }
        foreach (LineRenderer trail in trails)
            trail.enabled = false;
        ApplyLevelColor(1f);
    }

    void Update()
    {
        ApplyLevelColor(1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
        UpdateDanger();
    }

    // ---------- shape feedback ----------

    // The shape that just landed flashes white and bumps slightly. Rows about to clear are skipped,
    // they get their own effect.
    public void LockFlash(Transform shape, Color color)
    {
        foreach (Transform block in Blocks(shape))
        {
            if (Managers.Grid.IsRowFull(Mathf.RoundToInt(block.position.y)))
                continue;
            StartCoroutine(FlashBlock(block, color));
        }
    }

    // Quick bump after a successful turn, so the player sees it was taken.
    public void RotatePulse(Transform shape)
    {
        foreach (Transform block in Blocks(shape))
            StartCoroutine(Bump(block, 1.12f, PulseSeconds));
    }

    // Fading streak in each column the shape fell through.
    public void DropTrail(Transform shape, int distance, Color color)
    {
        if (distance <= 0 || trails == null)
            return;

        var tops = new SortedDictionary<int, int>(); // column -> highest landed row
        foreach (Transform block in Blocks(shape))
        {
            Vector2 v = Vector2Extension.roundVec2(block.position);
            int x = (int)v.x, y = (int)v.y;
            if (!tops.TryGetValue(x, out int top) || y > top)
                tops[x] = y;
        }

        foreach (Coroutine routine in trailRoutines)
            if (routine != null)
                StopCoroutine(routine);
        trailRoutines.Clear();

        int i = 0;
        foreach (KeyValuePair<int, int> column in tops)
        {
            if (i >= trails.Length)
                break;
            LineRenderer trail = trails[i++];
            trail.SetPosition(0, new Vector3(column.Key, column.Value + distance + 0.5f, 0.1f));
            trail.SetPosition(1, new Vector3(column.Key, column.Value + 0.5f, 0.1f));
            trailRoutines.Add(StartCoroutine(FadeTrail(trail, color)));
        }
        for (; i < trails.Length; i++)
            trails[i].enabled = false;
    }

    private IEnumerator FlashBlock(Transform block, Color color)
    {
        var renderer = block.GetComponent<Renderer>();
        Vector3 scale = BaseScale(block);
        for (float t = 0f; t < LockSeconds; t += Time.unscaledDeltaTime)
        {
            if (block == null)
                yield break;
            float k = t / LockSeconds;
            if (renderer != null)
                Block3DView.Tint(renderer, Color.Lerp(Color.white, color, k * k));
            block.localScale = scale * (1f + 0.08f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        if (block == null)
            yield break;
        if (renderer != null)
            Block3DView.Tint(renderer, color);
        block.localScale = scale;
    }

    private IEnumerator Bump(Transform block, float peak, float seconds)
    {
        Vector3 scale = BaseScale(block);
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            if (block == null)
                yield break;
            block.localScale = scale * Mathf.Lerp(1f, peak, Mathf.Sin(t / seconds * Mathf.PI));
            yield return null;
        }
        if (block != null)
            block.localScale = scale;
    }

    private IEnumerator FadeTrail(LineRenderer trail, Color color)
    {
        trail.enabled = true;
        for (float t = 0f; t < TrailSeconds; t += Time.unscaledDeltaTime)
        {
            float a = 0.5f * (1f - t / TrailSeconds);
            trail.startColor = new Color(color.r, color.g, color.b, 0f);
            trail.endColor = new Color(color.r, color.g, color.b, a);
            yield return null;
        }
        trail.enabled = false;
    }

    // Scale before any effect, so overlapping effects never leave a block too big.
    private Vector3 BaseScale(Transform block)
    {
        if (!baseScales.TryGetValue(block, out Vector3 scale))
        {
            scale = block.localScale;
            baseScales[block] = scale;
            if (baseScales.Count > 512)
                PruneScales();
        }
        return scale;
    }

    private void PruneScales()
    {
        var dead = new List<Transform>();
        foreach (Transform t in baseScales.Keys)
            if (t == null)
                dead.Add(t);
        foreach (Transform t in dead)
            baseScales.Remove(t);
    }

    private static IEnumerable<Transform> Blocks(Transform shape)
    {
        foreach (Transform child in shape)
            if (child.CompareTag("Block"))
                yield return child;
    }

    // ---------- board ----------

    // Highest visible row (the frame's top edge sits half a cell above it).
    public int TopRow => frameCorners != null ? Mathf.RoundToInt(frameCorners[2].y - 0.5f) : 15;

    // Shows only the cells in the given area, framed (the block puzzle board).
    public void ShowArea(RectInt area)
    {
        if (frameCorners == null)
            Start();
        if (area.Equals(shownArea))
            return;
        shownArea = area;

        foreach (SpriteRenderer cell in cells)
        {
            if (cell == null)
                continue;
            Vector3 p = transform.InverseTransformPoint(cell.transform.position);
            cell.enabled = area.width == 0 || area.Contains(new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)));
        }

        if (frameCorners == null)
            return;
        var corners = (Vector3[])frameCorners.Clone();
        if (area.width > 0)
        {
            corners[0].x = corners[3].x = area.xMin - 0.5f;
            corners[1].x = corners[2].x = area.xMax - 0.5f;
            corners[0].y = corners[1].y = area.yMin - 0.5f;
            corners[2].y = corners[3].y = area.yMax - 0.5f;
        }
        frame.SetPositions(corners);
        if (frameGlow != null)
            frameGlow.SetPositions(corners);
    }

    public void ShowWholeBoard()
    {
        ShowArea(new RectInt());
    }

    public Color LevelColor
    {
        get
        {
            int level = GameModes.SpeedsUp && Managers.Score != null ? FallSpeed.Level(Managers.Score.currentScore) : 0;
            return levelColors[level % levelColors.Length];
        }
    }

    private void ApplyLevelColor(float blend)
    {
        frameColor = Color.Lerp(frameColor, LevelColor, blend);
        if (frame != null)
            frame.startColor = frame.endColor = frameColor;
        if (frameGlow != null)
            frameGlow.startColor = frameGlow.endColor = new Color(frameColor.r, frameColor.g, frameColor.b, frameGlowAlpha);

        Color cell = Color.Lerp(cellColor, new Color(frameColor.r, frameColor.g, frameColor.b, cellColor.a), LevelBlend);
        foreach (SpriteRenderer c in cells)
            if (c != null)
                c.color = cell;
    }

    private void UpdateDanger()
    {
        if (danger == null)
            return;

        bool playing = Managers.Game != null && Managers.Game.isGameActive;
        float target = playing && HighestLanded() >= dangerRow
            ? 0.22f + 0.1f * Mathf.Sin(Time.unscaledTime * 5f)
            : 0f;
        Color c = danger.color;
        c.a = Mathf.MoveTowards(c.a, target, Time.unscaledDeltaTime * 0.8f);
        danger.color = c;
        danger.enabled = c.a > 0.001f;
    }

    // Highest row holding a landed block (-1 if empty).
    public static int HighestLanded()
    {
        Transform falling = Managers.Game.currentShape != null ? Managers.Game.currentShape.transform : null;
        for (int y = 19; y >= 0; y--)
            for (int x = 0; x < 10; x++)
            {
                Transform cell = Managers.Grid.gameGridcol[x].row[y];
                if (cell != null && cell.parent != falling)
                    return y;
            }
        return -1;
    }
}
