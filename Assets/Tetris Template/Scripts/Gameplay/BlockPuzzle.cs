using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Block puzzle mode: three pieces wait below an 8x8 board and are dragged onto it.
// A full row or column clears and scores; the run ends when no waiting piece fits anywhere.
// The board sits inside the normal board's area, so the camera, AR placement and effects are shared.
public class BlockPuzzle : MonoBehaviour
{
    public static BlockPuzzle Current { get; private set; }

    public const int Size = 8;
    private const int LeftColumn = 1;         // centred in the normal 10 columns
    private const int TopGap = 2;             // empty rows above, to balance it with the pieces below
    public const int TraySlots = 3;

    private const float TrayScale = 0.75f;     // waiting pieces are shown smaller...
    private const float TrayWidth = 2.6f;      // ...and long ones shrink further to fit their slot
    private const float LiftCells = 2.2f;      // a dragged piece floats this far above the finger
    private const float PickRadius = 1.9f;     // world units around a waiting piece that pick it up
    private const float FollowSharpness = 30f;
    private const float ReturnSharpness = 14f;
    private const float ClearSeconds = 0.32f;
    private const float SweepDelay = 0.03f;    // per cell away from the middle of the line
    private const float GameOverDelay = 0.7f;  // lets the last move be seen before the card shows
    private const int LinePoints = 100;        // 1, 2, 3, 4 lines at once: 100, 300, 600, 1000
    private const int ComboBonus = 50;         // per move in a row that clears something
    private const float Middle = (Size - 1) * 0.5f;
    private static readonly float[] SlotX = { 1.5f, 4.5f, 7.5f };
    private static readonly Color MultiColor = new Color(0.98f, 0.75f, 0.14f);
    private static readonly Color ComboColor = new Color(0.22f, 0.74f, 0.97f);

    [Tooltip("See-through material for the landing preview.")]
    public Material ghostMaterial;
    [Range(0f, 1f)]
    public float ghostOpacity = 0.35f;

    // Pieces drawn top row first ('#' = block).
    private static readonly string[][] ShapeRows =
    {
        new[] { "#" },
        new[] { "##" }, new[] { "#", "#" },
        new[] { "###" }, new[] { "#", "#", "#" },
        new[] { "####" }, new[] { "#", "#", "#", "#" },
        new[] { "#####" }, new[] { "#", "#", "#", "#", "#" },
        new[] { "##", "##" },
        new[] { "###", "###", "###" },
        new[] { "##", "#." }, new[] { "##", ".#" }, new[] { "#.", "##" }, new[] { ".#", "##" },
        new[] { "###", "#..", "#.." }, new[] { "###", "..#", "..#" }, new[] { "#..", "#..", "###" }, new[] { "..#", "..#", "###" },
        new[] { "###", ".#." }, new[] { ".#.", "###" }, new[] { "#.", "##", "#." }, new[] { ".#", "##", ".#" },
        new[] { ".##", "##." }, new[] { "##.", ".##" }, new[] { "#.", "##", ".#" }, new[] { ".#", "##", "#." },
        new[] { "#.", "#.", "##" }, new[] { ".#", ".#", "##" }, new[] { "###", "#.." }, new[] { "###", "..#" },
    };
    private static readonly Vector2Int[][] Shapes = BuildShapes();

    private class Piece
    {
        public Transform root;      // at the bottom left cell
        public Vector2Int[] cells;
        public Vector2 centre;      // middle of the piece, in cells
        public Color color;
        public int shape;
        public float trayScale;
    }

    private readonly Transform[,] board = new Transform[Size, Size];
    private readonly Dictionary<Transform, Color> blockColors = new Dictionary<Transform, Color>();
    private readonly Piece[] tray = new Piece[TraySlots];
    private readonly List<MeshRenderer> ghost = new List<MeshRenderer>();
    private readonly List<Transform> highlighted = new List<Transform>();
    private MaterialPropertyBlock ghostProperties;
    private Transform placed;

    private int dragging = -1;
    private Vector3 dragTarget;   // where the dragged piece's bottom left cell should be (scale 1)
    private int streak;
    private bool ending;

    // ---------- public ----------

    public int BottomRow => (BoardEffects.Current != null ? BoardEffects.Current.TopRow : 15) - TopGap - Size + 1;
    public bool IsDragging => dragging >= 0;

    public bool IsFilled(int x, int y) => board[x, y] != null;

    public int ShapeInSlot(int slot) => tray[slot] != null ? tray[slot].shape : -1;
    public int PiecesLeft
    {
        get
        {
            int n = 0;
            foreach (Piece piece in tray)
                if (piece != null)
                    n++;
            return n;
        }
    }

    public static Vector2Int[] ShapeCells(int shape) => Shapes[shape];
    public static int ShapeCount => Shapes.Length;

    // World position of a board cell.
    public Vector3 CellPosition(int x, int y) => new Vector3(LeftColumn + x, BottomRow + y, 0f);

    // World position a waiting piece is shown at.
    public Vector3 SlotPosition(int slot) => new Vector3(SlotX[slot], BottomRow - 2.5f, 0f);

    // A puzzle is on the board, even if the mode was already reset (game over card).
    public bool InUse => GameModes.Current == GameMode.Puzzle || placed != null || PiecesLeft > 0;

    void OnEnable()
    {
        Current = this;
        Block3DView.StyleChanged += RestyleGhost;
    }

    void OnDisable()
    {
        if (Current == this)
            Current = null;
        Block3DView.StyleChanged -= RestyleGhost;
    }

    public void Begin()
    {
        Clear();
        Managers.Game.BeginRun();
        Deal();
    }

    public void Clear()
    {
        StopAllCoroutines();
        dragging = -1;
        streak = 0;
        ending = false;
        HideGhost();
        highlighted.Clear();
        for (int s = 0; s < TraySlots; s++)
        {
            if (tray[s] != null && tray[s].root != null)
                Destroy(tray[s].root.gameObject);
            tray[s] = null;
        }
        for (int x = 0; x < Size; x++)
            for (int y = 0; y < Size; y++)
            {
                if (board[x, y] != null)
                    Destroy(board[x, y].gameObject);
                board[x, y] = null;
            }
        blockColors.Clear();
        if (placed != null)
            Destroy(placed.gameObject);
        placed = null;
    }

    // Fresh pieces for the given shapes (tests use this for a known tray).
    public void SetTray(params int[] shapes)
    {
        for (int s = 0; s < TraySlots; s++)
        {
            if (tray[s] != null && tray[s].root != null)
                Destroy(tray[s].root.gameObject);
            tray[s] = s < shapes.Length && shapes[s] >= 0 ? CreatePiece(shapes[s], s) : null;
        }
    }

    // Puts a single block on the board (tests use this to set up a position).
    public void Fill(int x, int y, Color color)
    {
        if (board[x, y] != null)
            return;
        Transform block = Block3DView.CreateBlock(Placed, color);
        block.position = CellPosition(x, y);
        board[x, y] = block;
        blockColors[block] = color;
    }

    public bool Fits(Vector2Int[] cells, int x, int y)
    {
        foreach (Vector2Int c in cells)
        {
            int cx = x + c.x, cy = y + c.y;
            if (cx < 0 || cx >= Size || cy < 0 || cy >= Size || board[cx, cy] != null)
                return false;
        }
        return true;
    }

    public bool FitsAnywhere(Vector2Int[] cells)
    {
        for (int x = 0; x < Size; x++)
            for (int y = 0; y < Size; y++)
                if (Fits(cells, x, y))
                    return true;
        return false;
    }

    // Places the waiting piece with its bottom left cell at board cell (x, y).
    public bool TryPlace(int slot, int x, int y)
    {
        Piece piece = tray[slot];
        if (piece == null || !Fits(piece.cells, x, y) || ending)
            return false;

        tray[slot] = null;
        if (dragging == slot)
            dragging = -1;
        HideGhost();
        ClearHighlight();

        piece.root.localScale = Vector3.one;
        piece.root.position = CellPosition(x, y);
        var blocks = new List<Transform>();
        foreach (Transform block in piece.root)
            blocks.Add(block);
        foreach (Transform block in blocks)
        {
            Vector3 p = block.position;
            int bx = Mathf.RoundToInt(p.x) - LeftColumn, by = Mathf.RoundToInt(p.y) - BottomRow;
            block.SetParent(Placed, true);
            block.position = CellPosition(bx, by);
            block.localScale = Vector3.one;
            board[bx, by] = block;
            blockColors[block] = piece.color;
        }
        Destroy(piece.root.gameObject);

        Managers.Audio.PlayDropSound();
        Haptics.Light();
        Managers.Score.OnScore(piece.cells.Length);

        int lines = ClearLines(out float middleY);
        if (lines > 0)
            AwardLines(lines, middleY);
        else
        {
            streak = 0;
            foreach (Transform block in blocks)
                if (block != null)
                    StartCoroutine(Bump(block));
        }

        if (PiecesLeft == 0)
            Deal();
        CheckForEnd();
        return true;
    }

    // ---------- tray ----------

    // Three random pieces; at least one must fit, or the deal is tried again a few times.
    private void Deal()
    {
        var shapes = new int[TraySlots];
        for (int attempt = 0; attempt < 12; attempt++)
        {
            bool anyFits = false;
            for (int s = 0; s < TraySlots; s++)
            {
                shapes[s] = Random.Range(0, Shapes.Length);
                anyFits |= FitsAnywhere(Shapes[shapes[s]]);
            }
            if (anyFits)
                break;
        }
        SetTray(shapes);
    }

    private Piece CreatePiece(int shape, int slot)
    {
        var piece = new Piece
        {
            shape = shape,
            cells = Shapes[shape],
            color = Managers.Palette.ColorFor(Random.Range(0, Managers.Palette.shapeColors.Length)),
        };
        Vector2Int max = Vector2Int.zero;
        foreach (Vector2Int c in piece.cells)
            max = Vector2Int.Max(max, c);
        piece.centre = new Vector2(max.x * 0.5f, max.y * 0.5f);
        piece.trayScale = Mathf.Min(TrayScale, TrayWidth / (Mathf.Max(max.x, max.y) + 1));

        piece.root = new GameObject("PuzzlePiece").transform;
        piece.root.SetParent(Managers.Game.blockHolder, false);
        foreach (Vector2Int c in piece.cells)
            Block3DView.CreateBlock(piece.root, piece.color).localPosition = new Vector3(c.x, c.y, 0f);

        piece.root.localScale = Vector3.zero; // pops in (see MoveTray)
        piece.root.position = SlotPosition(slot);
        return piece;
    }

    private Vector3 TrayPosition(int slot, Piece piece, float scale)
    {
        return SlotPosition(slot) - (Vector3)(piece.centre * scale);
    }

    void Update()
    {
        if (BoardEffects.Current != null)
        {
            if (InUse)
                BoardEffects.Current.ShowArea(new RectInt(LeftColumn, BottomRow, Size, Size));
            else
                BoardEffects.Current.ShowWholeBoard();
        }

        if (!CanControl())
            Release(false);
        else
            ReadPointer();

        MoveTray();
    }

    private bool CanControl()
    {
        return GameModes.Current == GameMode.Puzzle &&
               Managers.Game.isGameActive &&
               Managers.Game.State is GamePlayState &&
               !Managers.UI.IsPopupOpen &&
               !ending;
    }

    // Waiting pieces ease to their slots; the dragged one follows the finger at full size.
    private void MoveTray()
    {
        float follow = 1f - Mathf.Exp(-FollowSharpness * Time.unscaledDeltaTime);
        float settle = 1f - Mathf.Exp(-ReturnSharpness * Time.unscaledDeltaTime);
        for (int s = 0; s < TraySlots; s++)
        {
            Piece piece = tray[s];
            if (piece == null || piece.root == null)
                continue;

            bool held = s == dragging;
            float scale = Mathf.Lerp(piece.root.localScale.x, held ? 1f : piece.trayScale, held ? follow : settle);
            piece.root.localScale = Vector3.one * scale;
            Vector3 target = held ? dragTarget : TrayPosition(s, piece, scale);
            piece.root.position = Vector3.Lerp(piece.root.position, target, held ? follow : settle);
        }
    }

    // ---------- dragging ----------

    private void ReadPointer()
    {
        Pointer pointer = Pointer.current;
        if (pointer == null)
            return;

        Vector2 screen = pointer.position.ReadValue();
        if (pointer.press.wasPressedThisFrame)
        {
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!overUI && BoardPoint(screen, out Vector3 point))
                Pick(point);
        }

        if (dragging < 0)
            return;

        if (BoardPoint(screen, out Vector3 at))
            Drag(at);

        if (pointer.press.wasReleasedThisFrame)
            Release(true);
    }

    // Where the screen point meets the board's plane.
    private static bool BoardPoint(Vector2 screen, out Vector3 point)
    {
        point = Vector3.zero;
        Camera cam = Managers.Cam != null ? Managers.Cam.main : Camera.main;
        if (cam == null)
            return false;
        Ray ray = cam.ScreenPointToRay(screen);
        var plane = new Plane(Vector3.back, Vector3.zero);
        if (!plane.Raycast(ray, out float distance))
            return false;
        point = ray.GetPoint(distance);
        return true;
    }

    public void Pick(Vector3 point)
    {
        int best = -1;
        float bestDistance = PickRadius;
        for (int s = 0; s < TraySlots; s++)
        {
            if (tray[s] == null)
                continue;
            float d = Vector2.Distance(point, SlotPosition(s));
            if (d < bestDistance)
            {
                best = s;
                bestDistance = d;
            }
        }
        if (best < 0)
            return;

        dragging = best;
        Managers.Audio.PlayUIClick();
        Haptics.Light();
        Drag(point);
    }

    public void Drag(Vector3 point)
    {
        Piece piece = tray[dragging];
        dragTarget = point + Vector3.up * LiftCells - (Vector3)piece.centre;
        dragTarget.z = 0f;

        Vector2Int cell = SnapCell();
        bool fits = Fits(piece.cells, cell.x, cell.y);
        ShowGhost(fits ? piece : null, cell);
        Highlight(fits ? piece : null, cell);
    }

    // Board cell under the dragged piece's bottom left block.
    private Vector2Int SnapCell()
    {
        return new Vector2Int(Mathf.RoundToInt(dragTarget.x) - LeftColumn, Mathf.RoundToInt(dragTarget.y) - BottomRow);
    }

    // Drops the dragged piece: onto the board if it fits there, else back to its slot.
    private void Release(bool place)
    {
        if (dragging < 0)
            return;
        int slot = dragging;
        Vector2Int cell = SnapCell();
        dragging = -1;
        HideGhost();
        ClearHighlight();
        if (place && TryPlace(slot, cell.x, cell.y))
            return;
        if (place)
            Haptics.Light();
    }

    // ---------- landing preview ----------

    private void ShowGhost(Piece piece, Vector2Int cell)
    {
        int used = 0;
        if (piece != null && ghostMaterial != null)
        {
            if (ghostProperties == null)
                ghostProperties = new MaterialPropertyBlock();
            Color color = piece.color;
            color.a = ghostOpacity;
            ghostProperties.SetColor("_Color", color);
            foreach (Vector2Int c in piece.cells)
            {
                MeshRenderer block = GhostBlock(used++);
                block.transform.position = CellPosition(cell.x + c.x, cell.y + c.y);
                block.SetPropertyBlock(ghostProperties);
                block.gameObject.SetActive(true);
            }
        }
        for (int i = used; i < ghost.Count; i++)
            ghost[i].gameObject.SetActive(false);
    }

    private void HideGhost()
    {
        foreach (MeshRenderer block in ghost)
            if (block != null)
                block.gameObject.SetActive(false);
    }

    private MeshRenderer GhostBlock(int index)
    {
        while (ghost.Count <= index)
        {
            var go = new GameObject("PuzzleGhost");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * 0.92f;
            go.AddComponent<MeshFilter>().sharedMesh = Block3DView.CurrentMesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ghostMaterial;
            renderer.sortingOrder = 3;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ghost.Add(renderer);
        }
        return ghost[index];
    }

    private void RestyleGhost()
    {
        foreach (MeshRenderer block in ghost)
            if (block != null)
                block.GetComponent<MeshFilter>().sharedMesh = Block3DView.CurrentMesh;
    }

    // Blocks in the rows and columns the piece would complete light up in its colour.
    private void Highlight(Piece piece, Vector2Int cell)
    {
        ClearHighlight();
        if (piece == null)
            return;

        var filled = new HashSet<Vector2Int>();
        foreach (Vector2Int c in piece.cells)
            filled.Add(new Vector2Int(cell.x + c.x, cell.y + c.y));
        bool Full(int x, int y) => board[x, y] != null || filled.Contains(new Vector2Int(x, y));

        for (int i = 0; i < Size; i++)
        {
            bool row = true, column = true;
            for (int j = 0; j < Size && (row || column); j++)
            {
                row &= Full(j, i);
                column &= Full(i, j);
            }
            for (int j = 0; j < Size; j++)
            {
                if (row && board[j, i] != null)
                    highlighted.Add(board[j, i]);
                if (column && board[i, j] != null)
                    highlighted.Add(board[i, j]);
            }
        }
        Color glow = Color.Lerp(piece.color, Color.white, 0.35f);
        foreach (Transform block in highlighted)
            Block3DView.Tint(block.GetComponent<Renderer>(), glow);
    }

    private void ClearHighlight()
    {
        foreach (Transform block in highlighted)
            if (block != null && blockColors.TryGetValue(block, out Color color))
                Block3DView.Tint(block.GetComponent<Renderer>(), color);
        highlighted.Clear();
    }

    // ---------- clearing and scoring ----------

    // Empties every full row and column at once (a block on both goes once); returns how many lines.
    private int ClearLines(out float middleY)
    {
        var rows = new List<int>();
        var columns = new List<int>();
        for (int i = 0; i < Size; i++)
        {
            bool row = true, column = true;
            for (int j = 0; j < Size; j++)
            {
                row &= board[j, i] != null;
                column &= board[i, j] != null;
            }
            if (row)
                rows.Add(i);
            if (column)
                columns.Add(i);
        }

        middleY = 0f;
        int lines = rows.Count + columns.Count;
        if (lines == 0)
            return 0;

        var cells = new Dictionary<Transform, float>(); // block -> sweep delay
        foreach (int y in rows)
            for (int x = 0; x < Size; x++)
                cells[board[x, y]] = Mathf.Abs(x - Middle) * SweepDelay;
        foreach (int x in columns)
            for (int y = 0; y < Size; y++)
                if (!cells.ContainsKey(board[x, y]))
                    cells[board[x, y]] = Mathf.Abs(y - Middle) * SweepDelay;

        var sparks = new List<(Vector3, Color)>();
        foreach (Transform block in cells.Keys)
        {
            middleY += block.position.y;
            sparks.Add((block.position, blockColors[block]));
            blockColors.Remove(block);
        }
        middleY /= cells.Count;

        foreach (int y in rows)
            for (int x = 0; x < Size; x++)
                board[x, y] = null;
        foreach (int x in columns)
            for (int y = 0; y < Size; y++)
                board[x, y] = null;

        GameFeedback.Current?.BurstBlocks(sparks);
        StartCoroutine(Vanish(cells));
        return lines;
    }

    // Cleared blocks flash white, swell and shrink away from the middle of each line outwards.
    private IEnumerator Vanish(Dictionary<Transform, float> blocks)
    {
        foreach (Transform block in blocks.Keys)
            Block3DView.Tint(block.GetComponent<Renderer>(), Color.white);

        float last = Middle * SweepDelay;
        for (float t = 0f; t < ClearSeconds + last; t += Time.unscaledDeltaTime)
        {
            foreach (KeyValuePair<Transform, float> b in blocks)
            {
                if (b.Key == null)
                    continue;
                float k = Mathf.Clamp01((t - b.Value) / ClearSeconds);
                float size = k < 0.3f ? Mathf.Lerp(1f, 1.15f, k / 0.3f) : Mathf.Lerp(1.15f, 0f, (k - 0.3f) / 0.7f);
                b.Key.localScale = Vector3.one * size;
            }
            yield return null;
        }
        foreach (Transform block in blocks.Keys)
            if (block != null)
                Destroy(block.gameObject);
    }

    private void AwardLines(int lines, float middleY)
    {
        streak++;
        int points = LinePoints * lines * (lines + 1) / 2 + (streak - 1) * ComboBonus;
        Managers.Score.OnScore(points);
        Managers.Game.AddLines(lines);
        Managers.Audio.PlayLineClearSound();
        if (lines >= 3)
            Haptics.Heavy();
        else
            Haptics.Medium();

        GameFeedback feedback = GameFeedback.Current;
        if (feedback == null)
            return;
        feedback.ShowPoints(points, middleY);
        var message = new List<string>();
        if (lines >= 2)
            message.Add(Colored(string.Format(Localization.Get("fx.multi"), lines), MultiColor));
        if (streak >= 2)
            message.Add(Colored(string.Format(Localization.Get("fx.combo"), streak), ComboColor));
        if (message.Count > 0)
            feedback.Announce(string.Join("\n", message));
    }

    private static string Colored(string text, Color color)
    {
        return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";
    }

    private static IEnumerator Bump(Transform block)
    {
        const float Seconds = 0.14f;
        for (float t = 0f; t < Seconds; t += Time.unscaledDeltaTime)
        {
            if (block == null)
                yield break;
            block.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(t / Seconds * Mathf.PI));
            yield return null;
        }
        if (block != null)
            block.localScale = Vector3.one;
    }

    // ---------- game over ----------

    private void CheckForEnd()
    {
        foreach (Piece piece in tray)
            if (piece != null && FitsAnywhere(piece.cells))
                return;
        ending = true;
        StartCoroutine(EndSoon());
    }

    private IEnumerator EndSoon()
    {
        Haptics.Heavy();
        yield return new WaitForSecondsRealtime(GameOverDelay);
        ending = false;
        if (Managers.Game.isGameActive && GameModes.Current == GameMode.Puzzle)
            Managers.Game.SetState(typeof(GameOverState));
    }

    // ---------- helpers ----------

    private Transform Placed
    {
        get
        {
            if (placed == null)
            {
                placed = new GameObject("PuzzleBoard").transform;
                placed.SetParent(Managers.Game.blockHolder, false);
            }
            return placed;
        }
    }

    private static Vector2Int[][] BuildShapes()
    {
        var shapes = new Vector2Int[ShapeRows.Length][];
        for (int s = 0; s < ShapeRows.Length; s++)
        {
            string[] rows = ShapeRows[s];
            var cells = new List<Vector2Int>();
            for (int r = 0; r < rows.Length; r++)
                for (int x = 0; x < rows[r].Length; x++)
                    if (rows[r][x] == '#')
                        cells.Add(new Vector2Int(x, rows.Length - 1 - r));
            shapes[s] = cells.ToArray();
        }
        return shapes;
    }
}
