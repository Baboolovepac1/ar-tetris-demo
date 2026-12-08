using UnityEngine;

// Each shape prefab (by its index in SpawnManager.shapeTypes) has its own colour.
public class ColorManager : MonoBehaviour
{
    public Color[] shapeColors =
    {
        new Color(0.133f, 0.827f, 0.933f), // cyan
        new Color(0.659f, 0.333f, 0.969f), // purple
        new Color(0.980f, 0.800f, 0.082f), // yellow
        new Color(0.976f, 0.451f, 0.086f), // orange
        new Color(0.231f, 0.510f, 0.965f), // blue
        new Color(0.133f, 0.773f, 0.369f), // green
        new Color(0.937f, 0.267f, 0.267f), // red
        new Color(0.925f, 0.282f, 0.600f), // pink
        new Color(0.078f, 0.722f, 0.651f), // teal
        new Color(0.518f, 0.800f, 0.086f), // lime
    };

    public Color ColorFor(int shapeIndex)
    {
        if (shapeColors == null || shapeColors.Length == 0)
            return Color.white;
        return shapeColors[Mathf.Abs(shapeIndex) % shapeColors.Length];
    }
}
