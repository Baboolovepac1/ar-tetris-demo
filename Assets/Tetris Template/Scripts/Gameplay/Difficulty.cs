// Classic mode difficulties. The values stay as they were saved before Normal existed.
public static class Difficulty
{
    public const int Easy = 0;
    public const int Hard = 1;
    public const int Normal = 2;

    // Game speed multiplier.
    public static float TimeScale(int difficulty)
    {
        return difficulty == Hard ? 2f : difficulty == Normal ? 1.5f : 1f;
    }

    // Points multiplier for cleared lines.
    public static float PointScale(int difficulty)
    {
        return difficulty == Hard ? 2f : difficulty == Normal ? 1.5f : 1f;
    }

    // Hard adds one unusual shape to each bag.
    public static bool ExtraShapes(int difficulty)
    {
        return difficulty == Hard;
    }
}
