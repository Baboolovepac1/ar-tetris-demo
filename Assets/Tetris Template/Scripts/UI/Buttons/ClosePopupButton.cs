using UnityEngine;

// The X button of a popup. Popups are modal, so this is the only way to close them.
public class ClosePopupButton : MonoBehaviour
{
    [Tooltip("Popup closed by this button.")]
    public GameObject popUp;

    public void OnClickClose()
    {
        Managers.Audio.PlayUIClick();
        Managers.UI.ClosePopup(popUp);
    }
}
