using UnityEngine;
using UnityEngine.SceneManagement;

// Home button shared by the 2D and AR menus: leaves the current game and
// shows play mode selection in the lobby (the 2D scene).
public class QuitGameButton : MonoBehaviour
{
    public const int LobbySceneIndex = 0;

    // Set before loading the lobby so it opens mode selection on arrival.

    public static bool IsInLobby => SceneManager.GetActiveScene().buildIndex == LobbySceneIndex;

    // A paused game would be lost, so ask first.
    public void OnClickQuitButton()
    {
        Managers.Audio.PlayUIClick();

        if (Managers.Game.isGameActive && Managers.UI.popUps.quitConfirmPopUp != null)
        {
            Managers.UI.popUps.ActivateQuitConfirmPopUp();
            return;
        }
        Quit();
    }

    // "Leave" on the confirmation card.
    public void OnClickConfirmQuit()
    {
        Managers.Audio.PlayUIClick();
        Managers.UI.ClosePopup(Managers.UI.popUps.quitConfirmPopUp);
        Quit();
    }

    private void Quit()
    {
        if (!IsInLobby)
        {
            SceneManager.LoadScene(LobbySceneIndex);
            return;
        }

        Managers.Grid.ClearBoard();
        Managers.Score.ResetCurrentScore();
        SpawnManager.ResetForNewGame();
        Managers.Game.currentShape = null;
        Managers.Game.isGameActive = false;

        // Back to the main menu, where Classic / Arcade / AR start the next game.
        GameObject gameOver = Managers.UI.popUps.gameOverPopUp;
        if (gameOver != null && gameOver.activeSelf)
            Managers.UI.ClosePopup(gameOver);
        if (!(Managers.Game.State is MenuState))
            Managers.Game.SetState(typeof(MenuState));
        Managers.UI.MainMenuArrange();
    }
}
