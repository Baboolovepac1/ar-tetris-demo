using System.Collections;
using UnityEngine;

public enum Menus
{
    MAIN,
    INGAME,
    GAMEOVER
}

public class UIManager : MonoBehaviour
{
    public MainMenu mainMenu;
    public InGameUI inGameUI;
    public PopUp popUps;
    public GameObject activePopUp;
    public GameObject panel;

    [Tooltip("Full-screen dimmer behind popups; swallows every touch outside the popup.")]
    public GameObject modalBlocker;

    // Game over popup hidden (not closed) while Settings is shown on top of it.
    private CanvasGroup suspendedGameOver;

    private static readonly Vector3[] Corners = new Vector3[4];

    public void ActivateUI(Menus menutype)
    {
        if (menutype == Menus.MAIN)
            StartCoroutine(ActivateMainMenu());
        else if (menutype == Menus.INGAME)
            StartCoroutine(ActivateInGameUI());
    }

    IEnumerator ActivateMainMenu()
    {
        inGameUI.InGameUIEndAnimation();
        inGameUI.gameObject.SetActive(false);
        yield return new WaitForSeconds(0.3f);
        mainMenu.gameObject.SetActive(true);
        mainMenu.MainMenuStartAnimation();
    }

    IEnumerator ActivateInGameUI()
    {
        mainMenu.MainMenuEndAnimation();
        yield return new WaitForSeconds(0.3f);
        mainMenu.gameObject.SetActive(false);
        popUps.gameObject.SetActive(false);
        inGameUI.gameObject.SetActive(true);
        inGameUI.InGameUIStartAnimation();
    }

    void Update()
    {
        bool open = IsPopupOpen;
        if (modalBlocker != null && modalBlocker.activeSelf != open)
            modalBlocker.SetActive(open);
    }

    // True while any popup is on screen; gameplay input is ignored then.
    public bool IsPopupOpen
    {
        get
        {
            if (popUps == null || !popUps.gameObject.activeInHierarchy)
                return false;

            foreach (Transform child in popUps.transform)
                if (child.gameObject != panel && child.gameObject.activeSelf)
                    return true;
            return false;
        }
    }

    public bool IsGameOverShown =>
        popUps.gameOverPopUp != null && popUps.gameOverPopUp.activeInHierarchy;

    // Close buttons call this; popups no longer close by tapping outside.
    public void ClosePopup(GameObject popUp)
    {
        popUp.SetActive(false);
        if (activePopUp == popUp)
            activePopUp = null;
        if (panel != null)
            panel.SetActive(false);

        if (suspendedGameOver != null)
            ResumeGameOver();
    }

    // The top-right button stays usable on the game over screen and opens Settings.
    public void OpenSettingsOverGameOver()
    {
        GameObject gameOver = popUps.gameOverPopUp;
        suspendedGameOver = gameOver.GetComponent<CanvasGroup>();
        if (suspendedGameOver == null)
            suspendedGameOver = gameOver.AddComponent<CanvasGroup>();

        SetVisible(suspendedGameOver, false);
        popUps.ActivateSettingsPopUp();
    }

    private void ResumeGameOver()
    {
        SetVisible(suspendedGameOver, true);
        activePopUp = suspendedGameOver.gameObject;
        suspendedGameOver = null;
    }

    private static void SetVisible(CanvasGroup group, bool visible)
    {
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    public void MainMenuArrange()
    {
        bool inGame = Managers.Game.isGameActive;

        // Restart only makes sense mid-game. Home is also the way back from the AR scene.
        SetActiveIfPresent(mainMenu.restartButton, inGame);
        SetActiveIfPresent(mainMenu.quitButton, inGame || !QuitGameButton.IsInLobby);

        // Lobby: Classic / Arcade / AR start something new; Play resumes (or places the AR board).
        bool lobbyStart = !inGame && QuitGameButton.IsInLobby;
        SetActiveIfPresent(mainMenu.playButton, !lobbyStart);
        SetActiveIfPresent(mainMenu.classicButton, lobbyStart);
        SetActiveIfPresent(mainMenu.arcadeButton, lobbyStart);
        SetActiveIfPresent(mainMenu.arButton, lobbyStart);
        mainMenu.ShowPaused(inGame);
        if (!lobbyStart && !inGame && mainMenu.playLabel != null &&
            mainMenu.playButton != null && mainMenu.playButton.TryGetComponent(out ContinueButton play) &&
            play.AR != null && !play.AR.BoardPlaced)
            mainMenu.playLabel.SetKey("ar.place");
    }

    // Vertical part of the screen (viewport 0..1) left free for the board.
    public Vector2 FreeViewportBand(bool inGame)
    {
        if (inGame)
        {
            float top = inGameUI.hud != null ? ViewportY(inGameUI.hud, false, inGameUI.HudOffsetY) : 0.82f;
            return new Vector2(0.015f, top);
        }

        float logoBottom = mainMenu.tetrisLogoText != null
            ? ViewportY(mainMenu.tetrisLogoText.rectTransform, false, 0f) : 0.75f;
        float buttonsTop = mainMenu.layout != null
            ? ViewportY((RectTransform)mainMenu.layout.transform, true, 0f) : 0.12f;
        return new Vector2(buttonsTop, logoBottom);
    }

    // Viewport height (0 bottom, 1 top) of a rect's top or bottom edge, ignoring a temporary slide.
    private static float ViewportY(RectTransform rect, bool top, float slideY)
    {
        Canvas canvas = rect.GetComponentInParent<Canvas>(true);
        if (canvas == null)
            return top ? 0f : 1f;

        var canvasRect = (RectTransform)canvas.rootCanvas.transform;
        rect.GetWorldCorners(Corners);
        Vector3 local = canvasRect.InverseTransformPoint(top ? Corners[1] : Corners[0]);
        Rect area = canvasRect.rect;
        return Mathf.Clamp01((local.y - slideY - area.yMin) / area.height);
    }

    private static void SetActiveIfPresent(GameObject go, bool active)
    {
        if (go != null)
            go.SetActive(active);
    }
}
