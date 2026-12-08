using UnityEngine;

// Top-right button: pauses the game, or opens Settings on the game over screen.
public class GameBackButton : MonoBehaviour
{
    public void OnClickBackButton()
    {
        Managers.Audio.PlayUIClick();

        if (Managers.UI.IsGameOverShown)
        {
            Managers.UI.OpenSettingsOverGameOver();
            return;
        }

        if (Managers.UI.IsPopupOpen)
            return;

        Managers.Game.SetState(typeof(MenuState));
        SpawnManager.SetPreviewsVisible(false);
        GameManager.difficultyTemp = GameManager.difficulty;
        GameModes.Previous = GameModes.Current;
    }
}
