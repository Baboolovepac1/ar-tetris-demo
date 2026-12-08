
using UnityEngine;
using System.Collections;
using TMPro;

public class StatsUI : MonoBehaviour {

    public TMP_Text highScore;
    public TMP_Text timeSpent;
    public TMP_Text numberOfGames;

    public void ClearStats()
    {
        Managers.Game.stats.ClearStats();
        Managers.Game.SaveStats();
        Managers.Score.highScore = 0;
        Managers.UI.inGameUI.UpdateScoreUI();
        RefreshText();
    }

    void OnEnable()
    {
        RefreshText();
    }

    void RefreshText()
    {
        PlayerStats stats = Managers.Game.stats;
        SetText(highScore, stats.highScore.ToString());
        SetText(timeSpent, TimeUtil.SecondsToHMS(stats.timeSpent));
        SetText(numberOfGames, stats.numberOfGames.ToString());
    }

    // Some popups reuse this component without every label assigned.
    private static void SetText(TMP_Text label, string value)
    {
        if (label != null)
            label.text = value;
    }

}
