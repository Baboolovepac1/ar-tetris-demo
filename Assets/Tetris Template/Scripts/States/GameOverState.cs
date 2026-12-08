using UnityEngine;
using System.Collections;
using System;

public class GameOverState : _StatesBase {

	#region implemented abstract members of _StatesBase
	public override void OnActivate ()
	{
        Managers.Game.isGameActive = false;
        if (GameModes.CountsForHighScore)
            Managers.Game.stats.TrySetHighScore(Managers.Score.currentScore);
        else if (GameModes.Current == GameMode.Puzzle)
            GameModes.RecordPuzzle(Managers.Score.currentScore);
        Managers.Game.stats.numberOfGames++;
        Managers.Game.SaveStats();
        Managers.UI.popUps.ActivateGameOverPopUp();
        if (GameModes.LastRunCompleted)
            Managers.Audio.PlayWinSound();
        else
            Managers.Audio.PlayLoseSound();
       
        // Debug.Log ("<color=green>Game Over State</color> OnActive");	
	}

	public override void OnDeactivate ()
    {
        Managers.Adv.ShowRewardedAd();
        // Debug.Log ("<color=red>Game Over State</color> OnDeactivate");
	}

	public override void OnUpdate ()
	{
		// Debug.Log ("<color=yellow>Game Over State</color> OnUpdate");
	}
	#endregion

}
