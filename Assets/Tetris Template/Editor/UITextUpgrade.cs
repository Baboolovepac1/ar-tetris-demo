using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// Moves both scenes from legacy UI Text to TextMeshPro with the Baloo 2 font, tags labels for
// localization, adds a language switch to Settings and lines up the shared menu styling.
public static class UITextUpgrade
{
    private const string FontSourcePath = "Assets/Tetris Template/Font/Baloo2-Bold.ttf";
    private const string FontAssetPath = "Assets/Tetris Template/Font/Baloo2-Bold SDF.asset";
    private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
    private const string LegacyTextScriptGuid = "5f7201a12d95ffc409449d95f23cf332";

    private const float MinFontScale = 0.35f; // auto-size may shrink text to this share of its size
    private const float SettingsButtonOffsetX = 130f;
    private const float CaptionOffsetY = -190f;
    private const float HudLabelMaxSize = 60f;
    private const float InfoRowHeight = 115f;
    private const float InfoRowMaxSize = 42f;
    private const float LogoLineSpacing = -30f;

    // Captions sit on the light 2D board or on the AR camera feed.
    private static readonly Color DarkCaption = new Color(0.196f, 0.196f, 0.196f);
    private static readonly Color LightCaption = Color.white;

    // Baloo 2 is taller than the old font, so the HUD titles get smaller to clear the numbers.
    private static readonly string[] HudLabels = { "InGame_UI/ScoreLabel", "InGame_UI/HighScoreLabel" };

    // Menu button colours from the 2D scene, applied to the AR scene too.
    private static readonly Color PlayColor = new Color(0.302f, 0.835f, 0.690f);
    private static readonly Color RestartColor = new Color(0.929f, 0.584f, 0.290f);

    // Localization keys by label path under the UI root. "#n" is the n-th sibling with that name.
    private static readonly Dictionary<string, string> KeysByPath = new Dictionary<string, string>
    {
        { "InGame_UI/ScoreLabel", "hud.score" },
        { "InGame_UI/HighScoreLabel", "hud.best" },
        { "InGame_UI/NextLabel", "hud.next" },
        { "Popup/PlayerStats/Title", "stats.title" },
        { "Popup/PlayerStats/1stColumn/High Score", "stats.best" },
        { "Popup/PlayerStats/1stColumn/Time Spent", "stats.time" },
        { "Popup/PlayerStats/1stColumn/Number of Games", "stats.games" },
        { "Popup/GameOver/GameOverText", "gameover.title" },
        { "Popup/Difficulty/Title", "mode.title" },
        { "Popup/Difficulty/EasyButton/Text#0", "mode.easy" },
        { "Popup/Difficulty/EasyButton/Text#1", "mode.easy.desc" },
        { "Popup/Difficulty/HardButton/Text#0", "mode.hard" },
        { "Popup/Difficulty/HardButton/Text#1", "mode.hard.desc" },
        { "Popup/Difficulty/ARButton/Text#0", "mode.ar" },
        { "Popup/Difficulty/ARButton/Text#1", "mode.ar.desc" },
        { "Popup/ARinfo/Title", "arinfo.title" },
        { "Popup/ARinfo/1stColumn/High Score", "arinfo.step1" },
        { "Popup/ARinfo/1stColumn/Total Score", "arinfo.step2" },
        { "Popup/ARinfo/1stColumn/Time Spent", "arinfo.step3" },
        { "Popup/ARinfo/1stColumn/Number of Games", "arinfo.step4" },
    };

    // Replaced by one localized caption under the sound button.
    private static readonly string[] OldSoundCaptions = { "Sound/Image/OnTxt", "Sound/Image (1)/OffTxt" };

    // The AR stats popup had a "Total Score" row that nothing filled in; the 2D one never had it.
    private static readonly string[] UnusedStatsRows =
    {
        "Popup/PlayerStats/1stColumn/Total Score",
        "Popup/PlayerStats/2ndColumn/TotalScore",
    };

    [MenuItem("AR Tetris/Upgrade UI Text")]
    public static void Run()
    {
        // TMP Essentials (shaders, settings) import asynchronously; continue once they are in.
        if (!File.Exists(TmpSettingsPath))
        {
            ImportTmpResourcesThenRun();
            return;
        }

        TMP_FontAsset font = EnsureFontAsset();

        SceneEditing.Edit(GameScenes.GamePlay, scene => UpgradeScene(scene, font, isARScene: false));
        SceneEditing.Edit(GameScenes.AR, scene => UpgradeScene(scene, font, isARScene: true));
        Debug.Log("[UI Text] Done.");
    }

    public static bool IsNeeded()
    {
        foreach (string path in GameScenes.All)
        {
            string text = File.ReadAllText(path);
            if (text.Contains("guid: " + LegacyTextScriptGuid) || !text.Contains("m_Name: Language"))
                return true;
        }
        return false;
    }

    // ---------- Assets ----------

    private static void ImportTmpResourcesThenRun()
    {
        AssetDatabase.importPackageCompleted += OnTmpResourcesImported;
        AssetDatabase.importPackageFailed += OnTmpResourcesFailed;
        TMP_PackageResourceImporter.ImportResources(true, false, false);
    }

    private static void OnTmpResourcesImported(string packageName)
    {
        StopWaitingForImport();
        Run();
    }

    private static void OnTmpResourcesFailed(string packageName, string error)
    {
        StopWaitingForImport();
        Debug.LogError("[UI Text] Could not import TMP Essential Resources: " + error);
    }

    private static void StopWaitingForImport()
    {
        AssetDatabase.importPackageCompleted -= OnTmpResourcesImported;
        AssetDatabase.importPackageFailed -= OnTmpResourcesFailed;
    }

    private static TMP_FontAsset EnsureFontAsset()
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (font == null)
            font = CreateFontAsset();

        SetDefaultFont(font);
        return font;
    }

    private static TMP_FontAsset CreateFontAsset()
    {
        Font source = AssetDatabase.LoadAssetAtPath<Font>(FontSourcePath);
        TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
        font.name = Path.GetFileNameWithoutExtension(FontAssetPath);

        AssetDatabase.CreateAsset(font, FontAssetPath);
        font.atlasTextures[0].name = font.name + " Atlas";
        AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
        font.material.name = font.name + " Material";
        AssetDatabase.AddObjectToAsset(font.material, font);

        // Pre-render every UI character (incl. Vietnamese) so nothing is generated mid-game.
        string characters = string.Concat(Localization.AllTexts()) + "0123456789:.,!?-+ hms";
        font.TryAddCharacters(new string(characters.Distinct().ToArray()));

        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return font;
    }

    private static void SetDefaultFont(TMP_FontAsset font)
    {
        var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
        if (settings == null)
            return;

        var serialized = new SerializedObject(settings);
        serialized.FindProperty("m_defaultFontAsset").objectReferenceValue = font;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Scenes ----------

    private static void UpgradeScene(Scene scene, TMP_FontAsset font, bool isARScene)
    {
        Transform ui = FindRoot(scene, "UI");

        ConvertTexts(scene, ui, font, isARScene);
        ShrinkHudLabels(ui);
        TightenLogo(ui);
        EvenOutInfoRows(ui);
        RemoveUnusedStatsRows(ui);
        RebuildSettings(ui, font, isARScene ? LightCaption : DarkCaption);

        if (isARScene)
            MatchMenuColors(ui);
    }

    private static void ConvertTexts(Scene scene, Transform ui, TMP_FontAsset font, bool isARScene)
    {
        List<Text> texts = ui.GetComponentsInChildren<Text>(true).ToList();
        if (texts.Count == 0)
            return;

        var keys = texts.ToDictionary(t => t, t => KeyFor(t, ui, isARScene));
        var references = FindReferencesTo(scene, texts);

        foreach (Text text in texts)
        {
            TextMeshProUGUI tmp = ConvertText(text, font);
            if (keys[text] != null)
                tmp.gameObject.AddComponent<LocalizedText>().SetKey(keys[text]);
        }

        RestoreReferences(references);
        Debug.Log($"[UI Text] {scene.name}: converted {texts.Count} labels to TextMeshPro");
    }

    private static string KeyFor(Text text, Transform ui, bool isARScene)
    {
        if (text.transform.parent == ui && text.name == "Logo")
            return isARScene ? "logo.ar" : "logo.2d";

        string path = AnimationUtility.CalculateTransformPath(text.transform, ui);
        if (KeysByPath.TryGetValue(path, out string key))
            return key;

        int index = text.transform.parent.Cast<Transform>()
            .Where(sibling => sibling.name == text.name)
            .ToList()
            .IndexOf(text.transform);
        return KeysByPath.TryGetValue($"{path}#{index}", out key) ? key : null;
    }

    private static TextMeshProUGUI ConvertText(Text text, TMP_FontAsset font)
    {
        GameObject go = text.gameObject;
        string content = text.text;
        float size = text.resizeTextForBestFit ? text.resizeTextMaxSize : text.fontSize;
        TextAlignmentOptions alignment = ToTmpAlignment(text.alignment);
        Color color = text.color;
        bool raycastTarget = text.raycastTarget;
        bool wrap = text.horizontalOverflow == HorizontalWrapMode.Wrap;
        float lineSpacing = (text.lineSpacing - 1f) * 100f;

        Object.DestroyImmediate(text);
        var tmp = go.AddComponent<TextMeshProUGUI>();

        tmp.font = font;
        tmp.text = content.TrimEnd('\n');
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = raycastTarget;
        tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.lineSpacing = lineSpacing;
        ApplyAutoSize(tmp, size > 0 ? size : 72f);
        return tmp;
    }

    // Labels shrink to fit so longer translations never spill out of their box.
    private static void ApplyAutoSize(TMP_Text tmp, float maxSize)
    {
        tmp.enableAutoSizing = true;
        tmp.fontSizeMax = maxSize;
        tmp.fontSizeMin = Mathf.Max(10f, maxSize * MinFontScale);
        tmp.fontSize = maxSize;
    }

    private static TextAlignmentOptions ToTmpAlignment(TextAnchor anchor)
    {
        switch (anchor)
        {
            case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
            case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
            case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
            case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
            case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
            case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
            case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
            case TextAnchor.LowerRight: return TextAlignmentOptions.BottomRight;
            default: return TextAlignmentOptions.Center;
        }
    }

    // ---------- Reference rewiring ----------

    private struct TextReference
    {
        public Object owner;
        public string propertyPath;
        public GameObject label;
    }

    // Script fields now expect TMP_Text, so Unity no longer resolves their old links to legacy
    // Text components. The links are still in the scene file, so read them from there.
    private static List<TextReference> FindReferencesTo(Scene scene, List<Text> texts)
    {
        Dictionary<long, Text> textsById = texts.ToDictionary(LocalFileId);
        var behavioursById = new Dictionary<long, MonoBehaviour>();
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour != null)
                    behavioursById[LocalFileId(behaviour)] = behaviour;

        var references = new List<TextReference>();
        long ownerId = 0;
        foreach (string line in File.ReadLines(scene.path))
        {
            Match header = ObjectHeader.Match(line);
            if (header.Success)
            {
                ownerId = long.Parse(header.Groups[1].Value);
                continue;
            }

            Match field = TopLevelReference.Match(line);
            if (!field.Success ||
                !textsById.TryGetValue(long.Parse(field.Groups[2].Value), out Text text) ||
                !behavioursById.TryGetValue(ownerId, out MonoBehaviour owner))
                continue;

            references.Add(new TextReference
            {
                owner = owner,
                propertyPath = field.Groups[1].Value,
                label = text.gameObject,
            });
        }
        return references;
    }

    // "--- !u!114 &123456" starts each object in a scene file.
    private static readonly Regex ObjectHeader = new Regex(@"^--- !u!\d+ &(-?\d+)");
    // "  fieldName: {fileID: 123456}" is a top-level object field of that object.
    private static readonly Regex TopLevelReference = new Regex(@"^  (\w+): \{fileID: (-?\d+)\}");

    private static long LocalFileId(Object obj)
    {
        return unchecked((long)GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId);
    }

    private static void RestoreReferences(List<TextReference> references)
    {
        foreach (TextReference reference in references)
        {
            var serialized = new SerializedObject(reference.owner);
            serialized.FindProperty(reference.propertyPath).objectReferenceValue =
                reference.label.GetComponent<TextMeshProUGUI>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // ---------- Layout ----------

    private static void ShrinkHudLabels(Transform ui)
    {
        foreach (string path in HudLabels)
        {
            var label = ui.Find(path).GetComponent<TMP_Text>();
            label.fontSizeMax = Mathf.Min(label.fontSizeMax, HudLabelMaxSize);
            label.fontSize = label.fontSizeMax;
        }
    }

    // Two-line logos ("CHẾ ĐỘ AR") need tighter lines with Baloo 2.
    private static void TightenLogo(Transform ui)
    {
        ui.Find("Logo").GetComponent<TMP_Text>().lineSpacing = LogoLineSpacing;
    }

    // AR "How to play": the 4th step was hidden and rows had mixed heights and sizes.
    private static void EvenOutInfoRows(Transform ui)
    {
        Transform rows = ui.Find("Popup/ARinfo/1stColumn");
        if (rows == null)
            return;

        foreach (RectTransform row in rows)
        {
            row.gameObject.SetActive(true);
            row.sizeDelta = new Vector2(row.sizeDelta.x, InfoRowHeight);

            var label = row.GetComponent<TMP_Text>();
            label.fontSizeMax = InfoRowMaxSize;
            label.fontSize = InfoRowMaxSize;
            label.textWrappingMode = TextWrappingModes.Normal;
        }
    }

    private static void RemoveUnusedStatsRows(Transform ui)
    {
        foreach (string path in UnusedStatsRows)
        {
            Transform row = ui.Find(path);
            if (row != null)
                Object.DestroyImmediate(row.gameObject);
        }
    }

    // Settings: sound and language toggles side by side, each with a caption below.
    private static void RebuildSettings(Transform ui, TMP_FontAsset font, Color captionColor)
    {
        Transform settings = ui.Find("Popup/Settings");
        var menu = settings.GetComponent<SettingsMenu>();
        var sound = (RectTransform)settings.Find("Sound");

        foreach (string path in OldSoundCaptions)
        {
            Transform caption = settings.Find(path);
            if (caption != null)
                Object.DestroyImmediate(caption.gameObject);
        }

        if (settings.Find("Language") == null)
            CreateLanguageButton(settings, sound, menu, font, captionColor);

        sound.anchoredPosition = new Vector2(-SettingsButtonOffsetX, sound.anchoredPosition.y);
        if (menu.soundLabel == null)
            menu.soundLabel = CreateCaption(sound, font, "settings.sound.on", captionColor);

        EditorUtility.SetDirty(menu);
    }

    private static void CreateLanguageButton(Transform settings, RectTransform sound, SettingsMenu menu,
        TMP_FontAsset font, Color captionColor)
    {
        // Clone before the sound button gets its caption, then keep only the background.
        var language = (RectTransform)Object.Instantiate(sound.gameObject, settings).transform;
        language.name = "Language";
        for (int i = language.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(language.GetChild(i).gameObject);

        language.anchoredPosition = new Vector2(SettingsButtonOffsetX, sound.anchoredPosition.y);

        Button button = language.GetComponent<Button>();
        while (button.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(button.onClick, 0);
        UnityEventTools.AddPersistentListener(button.onClick, menu.ToggleLanguage);

        TextMeshProUGUI code = CreateLabel(language, "Code", font, "settings.language.code", 80f);
        Stretch(code.rectTransform);
        CreateCaption(language, font, "settings.language", captionColor);
    }

    private static LocalizedText CreateCaption(Transform button, TMP_FontAsset font, string key, Color color)
    {
        TextMeshProUGUI caption = CreateLabel(button, "Caption", font, key, 48f);
        caption.color = color;
        caption.rectTransform.sizeDelta = new Vector2(250f, 130f);
        caption.rectTransform.anchoredPosition = new Vector2(0f, CaptionOffsetY);
        return caption.GetComponent<LocalizedText>();
    }

    private static TextMeshProUGUI CreateLabel(Transform parent, string name, TMP_FontAsset font, string key, float size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);

        var label = go.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        ApplyAutoSize(label, size);

        go.AddComponent<LocalizedText>().SetKey(key);
        return label;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void MatchMenuColors(Transform ui)
    {
        SetButtonColor(ui, "Menu_UI/Play", PlayColor);
        SetButtonColor(ui, "Menu_UI/Restart", RestartColor);
    }

    private static void SetButtonColor(Transform ui, string path, Color color)
    {
        Transform button = ui.Find(path);
        if (button != null)
            button.GetComponent<Image>().color = color;
    }

    private static Transform FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == name)
                return root.transform;

        throw new System.Exception($"'{name}' not found in scene {scene.name}");
    }
}
