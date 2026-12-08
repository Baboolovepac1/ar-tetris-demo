using System.Collections.Generic;
using UnityEngine;

// Deals shapes from a shuffled "bag" (every standard shape once per round, so no long droughts),
// shows the next shape and lets the player hold one shape for later.
public class SpawnManager : MonoBehaviour
{
    private const int StandardShapes = 7;
    private const float PreviewScale = 0.6f;
    private static readonly Color UsedHoldTint = new Color(0.4f, 0.45f, 0.55f);

    public GameObject[] shapeTypes;
    public GameObject temp;
    public static GameObject next;
    public static GameObject held;
    public static bool isFirst = true;
    public int i; // index of the next shape

    private readonly List<int> bag = new List<int>();
    private int heldIndex = -1;
    private bool canHold;

    // Statics survive scene loads, so start every scene with a fresh preview.
    void Awake()
    {
        next = null;
        held = null;
        isFirst = true;
    }

    // Clears both previews; the next Spawn starts a new game (new bag, empty hold).
    public static void ResetForNewGame()
    {
        Destroy(next);
        Destroy(held);
        isFirst = true;
    }

    public static void SetPreviewsVisible(bool visible)
    {
        if (next != null)
            next.SetActive(visible);
        if (held != null)
            held.SetActive(visible);
    }

    public bool CanHold => canHold && Managers.Game.currentShape != null;

    public void Spawn()
    {
        if (isFirst)
        {
            Managers.Game.BeginRun();
            bag.Clear();
            heldIndex = -1;
            Destroy(held);
            showNext();
            isFirst = false;
        }

        Managers.UI.inGameUI.UpdateBoardRisk();
        SpawnShape(i);
        showNext();
        canHold = true;
        PaintHeld();
    }

    // Puts the falling shape aside: swaps with the held one, or takes the next shape if empty.
    // Allowed once per shape so it can't be used to stall forever.
    public void Hold()
    {
        if (!CanHold)
            return;

        TetrisShape current = Managers.Game.currentShape;
        int currentIndex = current.index;
        Managers.Grid.RemoveShape(current.transform);
        Destroy(current.gameObject);
        Managers.Game.currentShape = null;

        if (heldIndex < 0)
        {
            heldIndex = currentIndex;
            SpawnShape(i);
            showNext();
        }
        else
        {
            int swap = heldIndex;
            heldIndex = currentIndex;
            SpawnShape(swap);
        }

        canHold = false;
        ShowHeld();
        Managers.Audio.PlayUIClick();
    }

    private void SpawnShape(int index)
    {
        temp = Instantiate(shapeTypes[index]);
        TetrisShape shape = temp.GetComponent<TetrisShape>();
        shape.index = index;
        shape.Paint(Managers.Palette.ColorFor(index));
        Managers.Game.currentShape = shape;
        temp.transform.parent = Managers.Game.blockHolder;
        Managers.Input.isActive = true;
    }

    public void showNext()
    {
        i = DrawFromBag();

        Destroy(next);
        next = CreatePreview(i);
        PlacePreview();
    }

    // Easy: the 7 standard shapes in random order. Hard: plus one random extra shape per bag.
    private int DrawFromBag()
    {
        if (bag.Count == 0)
        {
            for (int s = 0; s < StandardShapes; s++)
                bag.Add(s);
            if (Difficulty.ExtraShapes(GameManager.difficulty) && shapeTypes.Length > StandardShapes)
                bag.Add(Random.Range(StandardShapes, shapeTypes.Length));

            for (int s = bag.Count - 1; s > 0; s--)
            {
                int r = Random.Range(0, s + 1);
                (bag[s], bag[r]) = (bag[r], bag[s]);
            }
        }

        int index = bag[bag.Count - 1];
        bag.RemoveAt(bag.Count - 1);
        return index;
    }

    private GameObject CreatePreview(int index)
    {
        GameObject preview = Instantiate(shapeTypes[index]);
        TetrisShape shape = preview.GetComponent<TetrisShape>();
        shape.isPreview = true;
        shape.index = index;
        shape.Paint(Managers.Palette.ColorFor(index));
        return preview;
    }

    private void ShowHeld()
    {
        Destroy(held);
        held = heldIndex >= 0 ? CreatePreview(heldIndex) : null;
        PaintHeld();
        PlacePreview();
    }

    // The held shape is greyed out until it can be swapped again.
    private void PaintHeld()
    {
        if (held == null)
            return;
        Color color = Managers.Palette.ColorFor(heldIndex);
        held.GetComponent<TetrisShape>().Paint(canHold ? color : color * UsedHoldTint);
    }

    // Centres the previews in their HUD frames.
    public void PlacePreview()
    {
        Place(next, PreviewSlot.Next);
        Place(held, PreviewSlot.Hold);
    }

    private static void Place(GameObject preview, PreviewSlot slot)
    {
        if (preview == null)
            return;

        Vector3 centre = Managers.Cam.PreviewPoint(slot, PreviewScale, out float scale);
        preview.transform.localScale = Vector3.one * scale;
        Bounds bounds = ShapeBounds(preview.transform);
        preview.transform.position += centre - bounds.center;
    }

    private static Bounds ShapeBounds(Transform shape)
    {
        var bounds = new Bounds(shape.position, Vector3.zero);
        bool first = true;
        foreach (Transform block in shape)
        {
            if (!block.CompareTag("Block"))
                continue;
            if (first)
            {
                bounds = new Bounds(block.position, Vector3.zero);
                first = false;
            }
            else
            {
                bounds.Encapsulate(block.position);
            }
        }
        return bounds;
    }
}

public enum PreviewSlot
{
    Next,
    Hold,
}
