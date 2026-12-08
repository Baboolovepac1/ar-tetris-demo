
using UnityEngine;
using System.Collections;
using System.Collections.Generic;


[System.Serializable]
public class Column
{
    public Transform[] row = new Transform[20];
}

public class GridManager : MonoBehaviour
{
    public Column[] gameGridcol = new Column[10];

    public bool InsideBorder(Vector2 pos)
    {
        return ((int)pos.x >= 0 && (int)pos.x < 10 && (int)pos.y >= 0);
    }

    // Points for clearing 1..4 rows at once (normal x1.5, hard x2). Clearing rows together
    // always beats clearing them one by one with a combo (2 singles = 250, 4 singles = 700).
    private static readonly int[] LinePoints = { 100, 300, 600, 1200 };
    private const int ExtraLinePoints = 400;    // each row beyond 4 (only with the hard mode shapes)
    private const int ComboBonus = 50;          // per step of the chain
    private const float FlashSeconds = 0.32f;
    private const float SweepDelay = 0.03f;     // per column away from the centre

    private static readonly Color FlashColor = new Color(1f, 1f, 1f);
    // "2 in 1!", "3 in 1!", "4 in 1!": warmer and bigger the more rows go at once.
    private static readonly Color[] MultiColors =
    {
        new Color(0.20f, 0.83f, 0.60f), new Color(0.98f, 0.55f, 0.18f), new Color(0.98f, 0.75f, 0.14f),
    };
    private static readonly int[] MultiSizes = { 100, 112, 125 }; // percent
    private static readonly Color ComboColor = new Color(0.22f, 0.74f, 0.97f);
    private static readonly Color LevelColor = new Color(0.13f, 0.77f, 0.37f);

    private int chain; // shapes in a row that cleared at least one line

    public void PlaceShape()
    {
        StartCoroutine(DeleteRows());
    }

    IEnumerator DeleteRows()
    {
        var full = new List<int>();
        for (int y = 0; y < 20; ++y)
            if (IsRowFull(y))
                full.Add(y);

        if (full.Count > 0)
        {
            chain++;
            Managers.Audio.PlayLineClearSound();
            Haptics.Medium();
            yield return FlashRows(full);

            // The board may have been cleared meanwhile (restart / quit).
            if (!Managers.Game.isGameActive)
                yield break;

            // Top row first, so the indices of the rows below stay valid.
            for (int i = full.Count - 1; i >= 0; i--)
            {
                if (!IsRowFull(full[i]))
                    continue;
                DeleteRow(full[i]);
                DecreaseRowsAbove(full[i] + 1);
            }

            AwardLines(full);
            if (!Managers.Game.isGameActive)
                yield break; // the run just ended (sprint finished)
        }
        else
        {
            chain = 0;
        }

        foreach (Transform t in Managers.Game.blockHolder)
            if (t.childCount <= 1)
                Destroy(t.gameObject);

        //New shape will be spawned
        Managers.Spawner.Spawn();
    }

    private void AwardLines(List<int> rows)
    {
        int lines = rows.Count;
        int points = LinePoints[Mathf.Min(lines, LinePoints.Length) - 1] +
                     Mathf.Max(0, lines - LinePoints.Length) * ExtraLinePoints +
                     (chain - 1) * ComboBonus;
        points = Mathf.RoundToInt(points * Difficulty.PointScale(GameManager.difficulty));

        int levelBefore = FallSpeed.Level(Managers.Score.currentScore);
        Managers.Score.OnScore(points);
        int levelAfter = GameModes.SpeedsUp ? FallSpeed.Level(Managers.Score.currentScore) : levelBefore;
        Managers.Game.AddLines(lines);

        GameFeedback feedback = GameFeedback.Current;
        if (feedback == null)
            return;

        float middle = 0f;
        foreach (int y in rows)
            middle += y;
        feedback.ShowPoints(points, middle / lines);

        var message = new List<string>();
        if (lines >= 2)
        {
            int tier = Mathf.Min(lines, 4) - 2;
            string text = string.Format(Localization.Get("fx.multi"), lines);
            message.Add("<size=" + MultiSizes[tier] + "%>" + Colored(text, MultiColors[tier]) + "</size>");
            if (lines >= 3)
                Haptics.Heavy();
        }
        if (chain >= 2)
            message.Add(Colored(string.Format(Localization.Get("fx.combo"), chain), ComboColor));
        if (levelAfter > levelBefore)
            message.Add(Colored(string.Format(Localization.Get("fx.level"), levelAfter + 1), LevelColor));
        if (message.Count > 0)
            feedback.Announce(string.Join("\n", message));
    }

    private static string Colored(string text, Color color)
    {
        return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";
    }

    // Cleared rows flash white, then a sweep runs from the centre outwards: each block swells,
    // shrinks away and bursts into sparks of its own colour.
    private IEnumerator FlashRows(List<int> rows)
    {
        var blocks = new List<Transform>();
        var scales = new List<Vector3>();
        var delays = new List<float>();
        var sparks = new List<(Vector3, Color)>();
        foreach (int y in rows)
        {
            for (int x = 0; x < 10; ++x)
            {
                Transform block = gameGridcol[x].row[y];
                if (block == null)
                    continue;
                blocks.Add(block);
                scales.Add(block.localScale);
                delays.Add(Mathf.Abs(x - 4.5f) * SweepDelay);
                if (block.TryGetComponent(out Renderer renderer))
                {
                    sparks.Add((block.position, Block3DView.GetColor(renderer)));
                    Block3DView.Tint(renderer, FlashColor);
                }
            }
        }
        GameFeedback.Current?.BurstBlocks(sparks);

        float last = 4.5f * SweepDelay;
        for (float t = 0f; t < FlashSeconds + last; t += Time.deltaTime)
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                if (blocks[i] == null)
                    continue;
                float k = Mathf.Clamp01((t - delays[i]) / FlashSeconds);
                float size = k < 0.3f ? Mathf.Lerp(1f, 1.15f, k / 0.3f) : Mathf.Lerp(1.15f, 0f, (k - 0.3f) / 0.7f);
                blocks[i].localScale = scales[i] * size;
            }
            yield return null;
        }
    }

    public bool IsRowFull(int y)
    {
        for (int x = 0; x < 10; ++x)
            if (gameGridcol[x].row[y] == null)
                return false;
        return true;
    }

    public void DeleteRow(int y)
    {
        for (int x = 0; x < 10; ++x)
        {
            Destroy(gameGridcol[x].row[y].gameObject);
            gameGridcol[x].row[y] = null;
        }
    }

    public void DecreaseRowsAbove(int y)
    {
        for (int i = y; i < 20; ++i)
            DecreaseRow(i);
    }

    public void DecreaseRow(int y)
    {
        for (int x = 0; x < 10; ++x)
        {
            if (gameGridcol[x].row[y] != null)
            {
                // Move one towards bottom
                gameGridcol[x].row[y - 1] = gameGridcol[x].row[y];
                gameGridcol[x].row[y] = null;

                // Update Block position
                gameGridcol[x].row[y - 1].position += new Vector3(0, -1, 0);
            }
        }
    }

    public bool IsValidGridPosition(Transform obj)
    {
        foreach (Transform child in obj)
        {
            if (child.gameObject.tag.Equals("Block"))
            {
                Vector2 v = Vector2Extension.roundVec2(child.position);

                if (!InsideBorder(v) || (int)v.y >= 20)
                    return false;

                // Block in grid cell (and not part of same group)?
                if (gameGridcol[(int)v.x].row[(int)v.y] != null &&
                    gameGridcol[(int)v.x].row[(int)v.y].parent != obj)
                    return false;
            }
        }
        return true;
    }

    // Rows the shape can still fall before it lands (0 = resting on something).
    public int DropDistance(Transform obj)
    {
        int distance = 0;
        while (distance < 20 && CanShift(obj, distance + 1))
            distance++;
        return distance;
    }

    private bool CanShift(Transform obj, int down)
    {
        foreach (Transform child in obj)
        {
            if (!child.CompareTag("Block"))
                continue;

            Vector2 v = Vector2Extension.roundVec2(child.position);
            v.y -= down;
            if (!InsideBorder(v) || v.y < 0)
                return false;

            Transform cell = (int)v.y < 20 ? gameGridcol[(int)v.x].row[(int)v.y] : null;
            if (cell != null && cell.parent != obj)
                return false;
        }
        return true;
    }

    // Forgets every cell the shape occupies (used when the shape is put on hold).
    public void RemoveShape(Transform obj)
    {
        for (int y = 0; y < 20; y++)
            for (int x = 0; x < 10; x++)
                if (gameGridcol[x].row[y] != null && gameGridcol[x].row[y].parent == obj)
                    gameGridcol[x].row[y] = null;
    }

    public void UpdateGrid(Transform obj)
    {
        for (int y = 0; y < 20; y++)
        {
            for (int x = 0; x < 10; x++)
            {
                if (gameGridcol[x].row[y] != null)
                {
                    if (gameGridcol[x].row[y].parent == obj)
                        gameGridcol[x].row[y] = null;
                }
            }
        }

        foreach (Transform child in obj)
        {
            if (child.gameObject.tag.Equals("Block"))
            {
                Vector2 v = Vector2Extension.roundVec2(child.position);
                gameGridcol[(int)v.x].row[(int)v.y] = child;
            }
        }
    }

    // Removes every landed block but keeps the given (falling) shape.
    public void ClearLockedBlocks(Transform keep)
    {
        for (int y = 0; y < 20; y++)
            for (int x = 0; x < 10; x++)
            {
                Transform block = gameGridcol[x].row[y];
                if (block == null || block.parent == keep)
                    continue;
                Destroy(block.gameObject);
                gameGridcol[x].row[y] = null;
            }
    }

    public void ClearBoard()
    {
        chain = 0;
        BlockPuzzle.Current?.Clear();
        StopAllCoroutines();
        for (int y = 0; y < 20; y++)
        {
            for (int x = 0; x < 10; x++)
            {
                if (gameGridcol[x].row[y] != null)
                {
                    Destroy(gameGridcol[x].row[y].gameObject);
                    gameGridcol[x].row[y] = null;
                }
            }
        }

        foreach (Transform t in Managers.Game.blockHolder)
            Destroy(t.gameObject);
    }

}
