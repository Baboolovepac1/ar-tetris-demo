using UnityEngine;
using System.Collections;

public class ShapeMovementController : MonoBehaviour {

    // Shapes always turn clockwise as seen by the player. The camera looks along +Z,
    // so a negative angle around Z appears clockwise on screen (and on the AR board).
    private const float ClockwiseDegrees = -90f;

    public Transform rotationPivot;
    public float transitionInterval = 0.8f; // fall delay at score 0, see FallSpeed
    public float fastTransitionInterval ;
    private float lastFall = 0;
    private bool isDropping;

    private float CurrentInterval => isDropping
        ? fastTransitionInterval
        : GameModes.SpeedsUp
            ? FallSpeed.Interval(transitionInterval, Managers.Score.currentScore)
            : transitionInterval;

    public void ShapeUpdate()
    {
        FreeFall();
    }

    // If the turned shape overlaps a wall, the floor or other blocks, these nudges are tried in order.
    private static readonly Vector2Int[] Kicks =
    {
        new Vector2Int(0, 0), new Vector2Int(-1, 0), new Vector2Int(1, 0), new Vector2Int(0, 1),
        new Vector2Int(-2, 0), new Vector2Int(2, 0), new Vector2Int(-1, 1), new Vector2Int(1, 1), new Vector2Int(0, 2),
    };
    private const int MaxLiftRows = 4; // upward nudges per shape, so turning can't stall it forever
    private int liftedRows;

    public void RotateClockwise()
    {
        transform.RotateAround(rotationPivot.position, Vector3.forward, ClockwiseDegrees);

        foreach (Vector2Int kick in Kicks)
        {
            if (liftedRows + kick.y > MaxLiftRows)
                continue;

            Vector3 offset = new Vector3(kick.x, kick.y, 0f);
            transform.position += offset;
            if (Managers.Grid.IsValidGridPosition(transform))
            {
                liftedRows += kick.y;
                Managers.Grid.UpdateGrid(transform);
                BoardEffects.Current?.RotatePulse(transform);
                return;
            }
            transform.position -= offset;
        }

        // No room even with a nudge: undo the turn.
        transform.RotateAround(rotationPivot.position, Vector3.forward, -ClockwiseDegrees);
    }

    public void MoveHorizontal(Vector2 direction)
    {
        float deltaMovement = (direction.Equals(Vector2.right)) ? 1.0f : -1.0f;

        // Modify position
        transform.position += new Vector3(deltaMovement, 0, 0);

        // Check if it's valid
        if (Managers.Grid.IsValidGridPosition(this.transform))// It's valid. Update grid.
        {
            Managers.Grid.UpdateGrid(this.transform);
        }
        else // It's not valid. revert movement operation.
        {
            transform.position += new Vector3(-deltaMovement, 0, 0);
        }
    }

    public void FreeFall()
    {
        if (Time.time - lastFall >= CurrentInterval)
        {
            // Modify position
            transform.position += Vector3.down;

            Managers.Audio.PlayDropSound();

            // See if valid
            if (Managers.Grid.IsValidGridPosition(this.transform))
            {
                // It's valid. Update grid.
                Managers.Grid.UpdateGrid(this.transform);
            }
            else
            {
                // It's not valid. revert.
                transform.position += new Vector3(0, 1, 0);
                Lock();
            }

            lastFall = Time.time;
        }
    }

    // Soft drop: falls fast but can still be steered.
    public void InstantFall()
    {
        isDropping = true;
    }

    // Hard drop: lands straight away and locks in place.
    public void HardDrop()
    {
        int distance = Managers.Grid.DropDistance(transform);
        transform.position += Vector3.down * distance;
        Managers.Grid.UpdateGrid(transform);
        BoardEffects.Current?.DropTrail(transform, distance, ShapeColor);
        Managers.Audio.PlayDropSound();
        Haptics.Light();
        Lock();
    }

    private Color ShapeColor => Managers.Palette.ColorFor(GetComponent<TetrisShape>().index);

    private void Lock()
    {
        enabled = false;
        GetComponent<TetrisShape>().enabled = false;
        Managers.Game.currentShape = null;
        BoardEffects.Current?.LockFlash(transform, ShapeColor);

        // Clear filled lines, then spawn the next shape
        Managers.Grid.PlaceShape();
    }
}
