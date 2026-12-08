using UnityEngine;

// Shapes fall faster as the score grows: every PointsPerLevel points shortens
// the delay between steps by SpeedUpPerLevel, down to MinInterval.
public static class FallSpeed
{
    public const int PointsPerLevel = 1000;
    private const float SpeedUpPerLevel = 0.85f;
    private const float MinInterval = 0.12f;

    public static int Level(int score)
    {
        return score / PointsPerLevel;
    }

    public static float Interval(float baseInterval, int score)
    {
        return Mathf.Max(MinInterval, baseInterval * Mathf.Pow(SpeedUpPerLevel, Level(score)));
    }
}
