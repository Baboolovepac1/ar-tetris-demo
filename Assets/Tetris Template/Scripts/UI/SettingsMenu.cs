using UnityEngine;

public class SettingsMenu : MonoBehaviour
{
    public GameObject soundCross;   // "sound off" icon
    public GameObject soundOnIcon;  // "sound on" icon, hidden while muted
    public LocalizedText soundLabel;

    public GameObject vibrationOnIcon;
    public GameObject vibrationOffIcon;
    public LocalizedText vibrationLabel;

    public GameObject blocks3DIcon;
    public GameObject blocks2DIcon;
    public LocalizedText blocksLabel;

    void OnEnable()
    {
        RefreshSound();
        RefreshVibration();
        RefreshBlocks();
    }

    // 3D rounded cubes or flat 2D tiles.
    public void ToggleBlockStyle()
    {
        Managers.Audio.PlayUIClick();
        Block3DView.Flat = !Block3DView.Flat;
        RefreshBlocks();
    }

    private void RefreshBlocks()
    {
        bool flat = Block3DView.Flat;
        if (blocks3DIcon != null)
            blocks3DIcon.SetActive(!flat);
        if (blocks2DIcon != null)
            blocks2DIcon.SetActive(flat);
        if (blocksLabel != null)
            blocksLabel.SetKey(flat ? "settings.blocks.2d" : "settings.blocks.3d");
    }

    public void ToggleVibration()
    {
        Haptics.Enabled = !Haptics.Enabled;
        Managers.Audio.PlayUIClick();
        RefreshVibration();
        Haptics.Medium(); // let the player feel it's on
    }

    private void RefreshVibration()
    {
        bool on = Haptics.Enabled;
        if (vibrationOnIcon != null)
            vibrationOnIcon.SetActive(on);
        if (vibrationOffIcon != null)
            vibrationOffIcon.SetActive(!on);
        if (vibrationLabel != null)
            vibrationLabel.SetKey(on ? "settings.vibration.on" : "settings.vibration.off");
    }

    public void TurnUpDownSound()
    {
        bool turnOn = AudioListener.volume == 0f;
        AudioListener.volume = turnOn ? 1f : 0f;
        RefreshSound();

        if (turnOn)
            Managers.Audio.PlayUIClick();
    }

    public void ToggleLanguage()
    {
        Managers.Audio.PlayUIClick();
        Localization.Toggle();
    }

    private void RefreshSound()
    {
        bool on = AudioListener.volume > 0f;

        if (soundCross != null)
            soundCross.SetActive(!on);
        if (soundOnIcon != null)
            soundOnIcon.SetActive(on);
        if (soundLabel != null)
            soundLabel.SetKey(on ? "settings.sound.on" : "settings.sound.off");
    }
}
