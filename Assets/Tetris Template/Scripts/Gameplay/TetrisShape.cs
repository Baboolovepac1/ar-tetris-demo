using UnityEngine;
using System.Collections;
using System;

public enum ShapeType
{
    I,
    T,
    O,
    L,
    J,
    S,
    Z
}

public class TetrisShape : MonoBehaviour
{
    [HideInInspector]
    public ShapeType type;

    [HideInInspector]
    public ShapeMovementController movementController;

    // The "next shape" preview is display-only and never takes part in the game.
    [HideInInspector]
    public bool isPreview;

    // Index in SpawnManager.shapeTypes (decides the colour, used by Hold).
    [HideInInspector]
    public int index;

    void Awake()
    {
        movementController = GetComponent<ShapeMovementController>();
        Block3DView.Apply(transform, Color.white);
    }

    // SpawnManager calls this right after spawning, with the prefab's colour.
    public void Paint(Color color)
    {
        Block3DView.SetColor(transform, color);
    }

    void Start()
    {
        if (isPreview)
            return;

        // Default position not valid? Then it's game over
        if (Managers.Grid.IsValidGridPosition(this.transform))
            return;

        Haptics.Heavy();
        Managers.Game.SetState(typeof(GameOverState));
    }
}
