
using UnityEngine;
using TMPro;
using System.Collections;


public class GameOverPopUp : MonoBehaviour {

    public TMP_Text gameOverScore;
    public LocalizedText title;
    public LocalizedText caption;

    private CloudLeaderboard leaderboard;

    void OnEnable()
    {
        GameManager.difficultyTemp = GameManager.difficulty;
        GameModes.Previous = GameModes.Current;

        // A finished sprint shows the time instead of the score.
        bool finished = GameModes.LastRunCompleted;
        if (title != null)
            title.SetKey(!finished ? "gameover.title" : GameModes.LastRunNewBest ? "sprint.best" : "sprint.done");
        if (caption != null)
            caption.SetKey(finished ? "sprint.time" : "gameover.score");
        gameOverScore.text = finished
            ? GameModes.FormatTime(GameModes.LastRunTime)
            : Managers.Score.currentScore.ToString();
        if (leaderboard == null)
            leaderboard = gameObject.AddComponent<CloudLeaderboard>();
        leaderboard.SetRun(gameOverScore.font, GameModes.Current, GameManager.difficulty, Managers.Score.currentScore);
        Managers.Score.ResetCurrentScore();
        SpawnManager.ResetForNewGame();
        //Managers.UI.panel.SetActive(true);
        GameManager.difficulty = 0;
        GameModes.Current = GameMode.Classic;
        
    }

    public void BackToMainMenu()
    {
        Managers.Grid.ClearBoard();
        Managers.Audio.PlayUIClick();
        Managers.UI.panel.SetActive(false);
        Managers.Game.SetState(typeof(MenuState));
        gameObject.SetActive(false);
    }
}
