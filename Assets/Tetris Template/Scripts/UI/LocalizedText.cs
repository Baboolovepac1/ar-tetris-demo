using TMPro;
using UnityEngine;

// Shows the text for `key` in the current language and follows language changes.
[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string key;

    private TMP_Text label;

    public string Key => key;

    public void SetKey(string newKey)
    {
        key = newKey;
        Refresh();
    }

    void OnEnable()
    {
        Localization.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        Localization.Changed -= Refresh;
    }

    private void Refresh()
    {
        if (string.IsNullOrEmpty(key))
            return;

        if (label == null)
            label = GetComponent<TMP_Text>();
        label.text = Localization.Get(key);
    }
}
