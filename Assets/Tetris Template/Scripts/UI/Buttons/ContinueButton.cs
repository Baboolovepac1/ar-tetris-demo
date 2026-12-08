using UnityEngine;

public class ContinueButton : MonoBehaviour
{
    public ARController AR;

    public void OnClickPlayButton()
    {
        Managers.Audio.PlayUIClick();

        // No active game yet: let the player pick a difficulty first.
        if (Managers.Game.blockHolder.childCount == 0)
            Managers.UI.popUps.ActivateDifficultyPopUp();
        else
            Managers.Game.SetState(typeof(GamePlayState));
    }

    // Main menu: Classic opens the difficulty card, Arcade the Sprint / Puzzle card.
    public void OnClickClassicButton()
    {
        Managers.Audio.PlayUIClick();
        Managers.UI.popUps.ActivateDifficultyPopUp();
    }

    public void OnClickArcadeButton()
    {
        Managers.Audio.PlayUIClick();
        Managers.UI.popUps.ActivateArcadePopUp();
    }

    public void OnClickContinueButton()
    {
        StartWithDifficulty(Difficulty.Easy, GameMode.Classic);
    }

    public void OnClickContinueNormalButton()
    {
        StartWithDifficulty(Difficulty.Normal, GameMode.Classic);
    }

    public void OnClickContinueHardButton()
    {
        StartWithDifficulty(Difficulty.Hard, GameMode.Classic);
    }

    public void OnClickSprintButton()
    {
        StartWithDifficulty(Difficulty.Easy, GameMode.Sprint);
    }

    public void OnClickPuzzleButton()
    {
        StartWithDifficulty(Difficulty.Easy, GameMode.Puzzle);
    }

    // AR: place the board and pick a difficulty in one flow, or resume a paused game.
    public void AROnClickContinueButton()
    {
        if (!AR.BoardPlaced)
        {
            AR.OnClick_PlaceObject();
            if (!AR.BoardPlaced)
                return;
            Managers.UI.MainMenuArrange();
        }

        if (Managers.Game.blockHolder.childCount == 0 && Managers.UI.popUps.difficultyPopUp != null)
        {
            Managers.Audio.PlayUIClick();
            Managers.UI.popUps.ActivateDifficultyPopUp();
        }
        else
        {
            Managers.Audio.PlayUIClick();
            Managers.Game.SetState(typeof(GamePlayState));
        }
    }

    private void StartWithDifficulty(int difficulty, GameMode mode)
    {
        PopUp popUps = Managers.UI.popUps;
        popUps.DeactivateDifficultyPopUp();
        if (popUps.arcadePopUp != null && popUps.arcadePopUp.activeSelf)
            popUps.DeactivateArcadePopUp();
        Managers.Audio.PlayUIClick();
        GameManager.difficulty = difficulty;
        GameModes.Current = mode;
        Managers.Game.SetState(typeof(GamePlayState));

        // On a fresh game the preview is created only after the camera zoom finishes.
        SpawnManager.SetPreviewsVisible(true);
    }
}
