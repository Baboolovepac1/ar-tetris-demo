using UnityEngine;

public enum GameMode
{
    Classic, // speeds up with the score, ends when the board fills
    Sprint,  // clear SprintLines lines as fast as possible
    Puzzle,  // drag pieces onto a 10x10 board, full rows and columns clear (see BlockPuzzle)
}

// Rules and records that depend on the play mode.
public static class GameModes
{
    public const int SprintLines = 40;
    private const string SprintBestKey = "ARTetris.SprintBest";
    private const string PuzzleBestKey = "ARTetris.PuzzleBest";

    public static GameMode Current = GameMode.Classic;
    public static GameMode Previous = GameMode.Classic; // restored by Restart after game over

    // Result of the last finished run, read by the game over popup.
    public static bool LastRunCompleted;
    public static bool LastRunNewBest;
    public static float LastRunTime;

    public static bool SpeedsUp => Current != GameMode.Puzzle;
    public static bool CountsForHighScore => Current != GameMode.Puzzle; // the puzzle keeps its own best

    // Best block puzzle score.
    public static int PuzzleBest
    {
        get => PlayerPrefs.GetInt(PuzzleBestKey, 0);
        private set
        {
            PlayerPrefs.SetInt(PuzzleBestKey, value);
            PlayerPrefs.Save();
        }
    }

    public static void RecordPuzzle(int score)
    {
        LastRunNewBest = score > PuzzleBest;
        if (LastRunNewBest)
            PuzzleBest = score;
    }

    // Best sprint time in seconds, 0 if never finished.
    public static float SprintBest
    {
        get => PlayerPrefs.GetFloat(SprintBestKey, 0f);
        private set
        {
            PlayerPrefs.SetFloat(SprintBestKey, value);
            PlayerPrefs.Save();
        }
    }

    public static void RecordSprint(float seconds)
    {
        LastRunCompleted = true;
        LastRunTime = seconds;
        LastRunNewBest = SprintBest <= 0f || seconds < SprintBest;
        if (LastRunNewBest)
            SprintBest = seconds;
    }

    public static string FormatTime(float seconds)
    {
        // Round to tenths first so 59.96 s shows as 1:00.0, not 0:60.0.
        int tenths = Mathf.RoundToInt(Mathf.Max(0f, seconds) * 10f);
        int minutes = tenths / 600;
        int rest = tenths % 600;
        return minutes + ":" + (rest / 10).ToString("00") + "." + (rest % 10);
    }
}
