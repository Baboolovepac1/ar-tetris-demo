using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static int difficulty = Difficulty.Easy; // see Difficulty
    public static int difficultyTemp = 0;

    public bool isGameActive;
    public TetrisShape currentShape;
    public Transform blockHolder;
    public PlayerStats stats;

    // Progress of the current run (used by Sprint).
    public int linesCleared;
    public float runTime;

    private _StatesBase currentState;
    public _StatesBase State
    {
        get { return currentState; }
    }

    void Awake()
    {
        // Mobile defaults to 30 fps, which makes touch controls feel sluggish.
        Application.targetFrameRate = 60;
        isGameActive = false;
        LoadStats();
    }

    void Start()
    {
        SetState(typeof(MenuState));
    }

    void Update()
    {
        Time.timeScale = Difficulty.TimeScale(difficulty);

        if (currentState != null)
            currentState.OnUpdate();
    }

    // Changes the current game state
    public void SetState(System.Type newStateType)
    {
        if (currentState != null)
            currentState.OnDeactivate();

        currentState = GetComponentInChildren(newStateType) as _StatesBase;
        if (currentState != null)
            currentState.OnActivate();
    }

    public void BeginRun()
    {
        linesCleared = 0;
        runTime = 0f;
        GameModes.LastRunCompleted = false;
    }

    public void AddLines(int lines)
    {
        linesCleared += lines;
        if (GameModes.Current == GameMode.Sprint && linesCleared >= GameModes.SprintLines)
        {
            GameModes.RecordSprint(runTime);
            SetState(typeof(GameOverState));
        }
    }

    public void SaveStats()
    {
        StatsStorage.Save(stats);
    }

    // Work on a runtime copy so play sessions never overwrite the asset.
    private void LoadStats()
    {
        stats = (stats != null) ? Instantiate(stats) : ScriptableObject.CreateInstance<PlayerStats>();
        stats.ClearStats();
        StatsStorage.Load(stats);
    }

    void OnApplicationPause(bool paused)
    {
        if (paused)
            SaveStats();
    }

    void OnApplicationQuit()
    {
        SaveStats();
    }
}
