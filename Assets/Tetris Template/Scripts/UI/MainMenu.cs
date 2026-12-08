using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    private const string PausedKey = "pause.title";

    public TMP_Text tetrisLogoText;
    public GameObject menuButtons;
    public GameObject restartButton;
    public GameObject quitButton;
    [Tooltip("Resume (2D, paused) or Play (AR).")]
    public GameObject playButton;
    public LocalizedText playLabel;
    [Tooltip("Lobby only, before a game starts.")]
    public GameObject classicButton;
    public GameObject arcadeButton;
    public GameObject arButton;

    public LayoutGroup layout;

    [Tooltip("Extra objects shown only with the menu (e.g. the AR info button).")]
    public GameObject[] menuOnly;

    private LocalizedText logoKey;
    private string titleKey;

    void Awake()
    {
        layout = GetComponent<LayoutGroup>();
        logoKey = tetrisLogoText != null ? tetrisLogoText.GetComponent<LocalizedText>() : null;
        if (logoKey != null)
            titleKey = logoKey.Key;
    }

    void OnEnable()
    {
        tetrisLogoText.enabled = true;
        menuButtons.SetActive(true);
        SetMenuOnly(true);
    }

    void OnDisable()
    {
        tetrisLogoText.enabled = false;
        menuButtons.SetActive(false);
        SetMenuOnly(false);
    }

    private void SetMenuOnly(bool visible)
    {
        if (menuOnly == null)
            return;
        foreach (GameObject go in menuOnly)
            if (go != null)
                go.SetActive(visible);
    }

    // The title reads "Paused" while a game is in progress.
    public void ShowPaused(bool paused)
    {
        if (logoKey != null && !string.IsNullOrEmpty(titleKey))
            logoKey.SetKey(paused ? PausedKey : titleKey);
        if (playLabel != null)
            playLabel.SetKey(paused ? "menu.resume" : "menu.play");
    }

    public void DisableMenuButtons()
    {
        menuButtons.SetActive(false);
    }

    public void MainMenuStartAnimation()
    {
    }

    public void MainMenuEndAnimation()
    {
    }
}
