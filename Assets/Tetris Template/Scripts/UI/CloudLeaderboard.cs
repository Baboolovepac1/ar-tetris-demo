using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

// The player chooses when the score and anonymous installation ID are sent.
public sealed class CloudLeaderboard : MonoBehaviour
{
    private const string UrlKey = "ARTetris.Cloud.Url";
    private const string PlayerKey = "ARTetris.Cloud.Player";
    private const string DemoUrl = "https://leaderboard-production-116b9242.up.railway.app";
    private static readonly Color Navy = new Color32(16, 22, 49, 255);
    private static readonly Color Blue = new Color32(28, 79, 132, 255);
    private static readonly Color Cyan = new Color32(130, 232, 255, 255);

    [Serializable] private class Submission { public string board, player_id; public int score; }
    [Serializable] private class Receipt { public int best_score; }
    [Serializable] private class Entry { public string name; public int score; }
    [Serializable] private class Ranking { public Entry[] entries; }

    private Button open, submit, refresh;
    private TMP_Text title, identity, rows, status;
    private TMP_FontAsset font;
    private GameObject overlay;
    private InputField endpoint;
    private string board;
    private int score;
    private Coroutine request;

    public void SetRun(TMP_FontAsset runFont, GameMode mode, int difficulty, int runScore)
    {
        font = runFont;
        score = runScore;
        string style = QuitGameButton.IsInLobby ? "2d" : "ar";
        string level = difficulty == Difficulty.Hard ? "hard" : difficulty == Difficulty.Normal ? "normal" : "easy";
        board = style + "-" + level;

        if (open == null)
        {
            RectTransform area = Region(transform, "Cloud leaderboard", new Vector2(.17f, 0f), new Vector2(.83f, 0f));
            area.sizeDelta = new Vector2(0f, 100f);
            area.anchoredPosition = new Vector2(0f, -64f);
            open = ActionButton(area, "Cloud leaderboard", Open);
            open.GetComponentInChildren<TMP_Text>().fontSizeMax = 42f;
        }
        open.gameObject.SetActive(mode == GameMode.Classic);
    }

    private void Open()
    {
        if (overlay == null)
            BuildOverlay();
        string id = PlayerId();
        title.text = "Cloud leaderboard  /  " + board.ToUpperInvariant();
        identity.text = "Player-" + id.Substring(0, 6).ToUpperInvariant() + "   |   This run: " + score;
        endpoint.SetTextWithoutNotify(PlayerPrefs.GetString(UrlKey, DemoUrl));
        rows.text = "";
        status.text = "Enter the API URL, then submit or refresh.";
        overlay.SetActive(true);
        if (!string.IsNullOrWhiteSpace(endpoint.text))
            StartRequest(false);
    }

    private void Close()
    {
        if (request != null)
        {
            StopCoroutine(request);
            request = null;
        }
        if (overlay != null)
            overlay.SetActive(false);
        if (submit != null)
            SetBusy(false);
    }

    private void OnDisable() => Close();

    private void OnDestroy()
    {
        if (overlay != null)
            Destroy(overlay);
    }

    private static string PlayerId()
    {
        string id = PlayerPrefs.GetString(PlayerKey);
        if (Guid.TryParseExact(id, "N", out _))
            return id;
        id = Guid.NewGuid().ToString("N");
        PlayerPrefs.SetString(PlayerKey, id);
        PlayerPrefs.Save();
        return id;
    }

    private void StartRequest(bool send)
    {
        if (request != null)
            return;

        if (!TryGetBaseUrl(endpoint.text, out string url))
        {
            status.text = "Enter a valid HTTPS API URL.";
            return;
        }

        PlayerPrefs.SetString(UrlKey, url);
        PlayerPrefs.Save();
        SetBusy(true);
        request = StartCoroutine(Sync(url, send));
    }

    private static bool TryGetBaseUrl(string input, out string url)
    {
        url = null;
        if (!Uri.TryCreate(input.Trim(), UriKind.Absolute, out Uri uri) ||
            uri.UserInfo.Length > 0 || uri.Query.Length > 0 || uri.Fragment.Length > 0)
            return false;
        bool local = Application.isEditor && uri.IsLoopback && uri.Scheme == Uri.UriSchemeHttp;
        if (!local && uri.Scheme != Uri.UriSchemeHttps)
            return false;
        url = uri.AbsoluteUri.TrimEnd('/');
        return true;
    }

    private IEnumerator Sync(string url, bool send)
    {
        string saved = "";
        if (send)
        {
            status.text = "Sending score…";
            var data = new Submission { board = board, player_id = PlayerId(), score = score };
            using var post = new UnityWebRequest(url + "/v1/scores", UnityWebRequest.kHttpVerbPOST);
            post.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(data)));
            post.downloadHandler = new DownloadHandlerBuffer();
            post.SetRequestHeader("Content-Type", "application/json");
            post.timeout = 8;
            yield return post.SendWebRequest();
            if (post.result != UnityWebRequest.Result.Success ||
                !TryRead(post.downloadHandler.text, out Receipt receipt))
            {
                Finish("Score upload failed. Check the URL or connection and retry.");
                yield break;
            }
            saved = "Score saved. Cloud best: " + receipt.best_score + ".";
        }

        status.text = "Loading ranking…";
        using var get = UnityWebRequest.Get(url + "/v1/leaderboard?board=" + board + "&limit=5");
        get.timeout = 8;
        yield return get.SendWebRequest();
        if (get.result != UnityWebRequest.Result.Success ||
            !TryRead(get.downloadHandler.text, out Ranking ranking) || ranking.entries == null)
        {
            Finish(saved.Length > 0 ? saved + " Refresh failed." : "Cloud unavailable. Check the URL or connection.");
            yield break;
        }

        var content = new StringBuilder();
        for (int i = 0; i < ranking.entries.Length; i++)
        {
            Entry entry = ranking.entries[i];
            content.Append(i + 1).Append(".   ").Append(entry.name).Append("     ").Append(entry.score).AppendLine();
        }
        rows.text = ranking.entries.Length == 0 ? "No scores yet." : content.ToString();
        Finish(saved.Length > 0 ? saved : "Ranking received from cloud API.");
    }

    private static bool TryRead<T>(string json, out T response) where T : class
    {
        try { response = JsonUtility.FromJson<T>(json); }
        catch (ArgumentException) { response = null; }
        return response != null;
    }

    private void Finish(string message)
    {
        status.text = message;
        request = null;
        SetBusy(false);
    }

    private void SetBusy(bool busy)
    {
        submit.interactable = !busy;
        refresh.interactable = !busy;
        endpoint.interactable = !busy;
    }

    private void BuildOverlay()
    {
        overlay = new GameObject("Cloud Ranking", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = .5f;
        overlay.AddComponent<Image>().color = new Color(0f, 0f, 0f, .78f);

        RectTransform card = Region(overlay.transform, "Cloud card", new Vector2(.055f, .19f), new Vector2(.945f, .81f));
        card.gameObject.AddComponent<Image>().color = Navy;
        title = Label(Slot(card, "Title", .86f, .98f), "", 64f);
        title.color = Cyan;
        identity = Label(Slot(card, "This run", .76f, .87f), "", 42f);

        var urlArea = Slot(card, "API URL", .66f, .75f);
        urlArea.gameObject.AddComponent<Image>().color = new Color32(38, 49, 76, 255);
        endpoint = urlArea.gameObject.AddComponent<InputField>();
        endpoint.lineType = InputField.LineType.SingleLine;
        endpoint.contentType = InputField.ContentType.Custom;
        endpoint.keyboardType = TouchScreenKeyboardType.URL;
        endpoint.characterLimit = 200;
        endpoint.textComponent = UrlText(urlArea, "URL", "", Color.white);
        endpoint.placeholder = UrlText(urlArea, "Placeholder", "https://your-api.up.railway.app", Cyan);
        endpoint.targetGraphic = urlArea.GetComponent<Image>();

        rows = Label(Slot(card, "Ranking", .26f, .64f), "", 54f);
        status = Label(Slot(card, "Status", .16f, .27f), "", 36f);
        submit = ActionButton(Region(card, "Submit", new Vector2(.07f, .08f), new Vector2(.49f, .16f)), "Submit score", () => StartRequest(true));
        refresh = ActionButton(Region(card, "Refresh", new Vector2(.51f, .08f), new Vector2(.75f, .16f)), "Refresh", () => StartRequest(false));
        ActionButton(Region(card, "Close", new Vector2(.77f, .08f), new Vector2(.93f, .16f)), "Close", Close);
    }

    private static Text UrlText(RectTransform parent, string name, string value, Color color)
    {
        RectTransform area = Region(parent, name, new Vector2(.04f, 0f), new Vector2(.96f, 1f));
        var label = area.gameObject.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 32;
        label.alignment = TextAnchor.MiddleLeft;
        label.supportRichText = false;
        label.raycastTarget = false;
        label.text = value;
        label.color = color;
        return label;
    }

    private Button ActionButton(RectTransform area, string label, UnityEngine.Events.UnityAction action)
    {
        Image background = area.gameObject.AddComponent<Image>();
        background.color = Blue;
        Button button = area.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        Label(Region(area, "Label", new Vector2(.04f, 0f), new Vector2(.96f, 1f)), label, 44f);
        button.onClick.AddListener(action);
        return button;
    }

    private TMP_Text Label(RectTransform area, string value, float max)
    {
        var label = area.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = value;
        label.enableAutoSizing = true;
        label.fontSizeMin = 20f;
        label.fontSizeMax = max;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.richText = false;
        return label;
    }

    private static RectTransform Slot(Transform card, string name, float bottom, float top) =>
        Region(card, name, new Vector2(.07f, bottom), new Vector2(.93f, top));

    private static RectTransform Region(Transform parent, string name, Vector2 min, Vector2 max)
    {
        var area = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        area.SetParent(parent, false);
        area.anchorMin = min;
        area.anchorMax = max;
        area.offsetMin = Vector2.zero;
        area.offsetMax = Vector2.zero;
        return area;
    }
}
