using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// Eighth step: neon look. Glowing outlined cards and buttons, a pixel font, a starry gradient
// backdrop, a main menu with big Classic / Arcade / AR buttons over a bar of labelled tiles,
// Easy / Normal / Hard in Classic, and the 3D / 2D block choice in Settings.
public static partial class UIRedesign
{
    private const string NeonMarker = "MenuBar";
    private const string PuzzleMarker = "PuzzleButton";
    private const string PixelFontPath = "Assets/Tetris Template/Font/VT323-Regular.ttf";
    private const string PixelFontAssetPath = "Assets/Tetris Template/Font/VT323-Regular SDF.asset";
    private const string PixelCalloutPath = "Assets/Tetris Template/Font/VT323-Regular SDF Callout.mat";
    private const float PixelFontScale = 1.2f; // VT323 letters are smaller than the sizes were picked for

    // First pixel font, replaced by VT323.
    private const string OldPixelFontAssetPath = "Assets/Tetris Template/Font/Tiny5-Bold SDF.asset";
    private const string OldPixelCalloutPath = "Assets/Tetris Template/Font/Tiny5-Bold SDF Callout.mat";
    private static readonly string[] OldPixelFontFiles =
    {
        OldPixelFontAssetPath, OldPixelCalloutPath,
        "Assets/Tetris Template/Font/Tiny5-Bold.ttf", "Assets/Tetris Template/Font/Tiny5-OFL.txt",
    };

    private static readonly Color NCyan = Hex(0x22D3EE);
    private static readonly Color NCyanSoft = Hex(0x7DE8FF);
    private static readonly Color NViolet = Hex(0xA855F7);
    private static readonly Color NPink = Hex(0xF472B6);
    private static readonly Color NGreen = Hex(0x34D399);
    private static readonly Color NAmber = Hex(0xFBBF24);
    private static readonly Color NBlue = Hex(0x60A5FA);
    private static readonly Color NRed = Hex(0xF87171);
    private static readonly Color NMuted = Hex(0xA5B4E0);
    private static readonly Color NSlot = Hex(0x181C50);
    private static readonly Color NSlotAR = Hex(0x181C50, 0.7f);
    private static readonly Color NDim = Hex(0x06031A, 0.8f);
    private static readonly Color NBackground = Hex(0x0B0F33);

    private static Sprite neon, neonLine;
    private static bool buildingAR; // AR menu buttons are smaller, the board must stay visible

    [MenuItem("AR Tetris/Apply Neon UI")]
    public static void RunNeonUI()
    {
        ConfigureSprites();
        rounded = LoadSprite("ui_rounded");
        roundedOutline = LoadSprite("ui_rounded_outline");
        neon = LoadSprite("ui_neon");
        neonLine = LoadSprite("ui_neon_line");
        TMP_FontAsset pixel = EnsurePixelFont();
        Material callout = EnsurePixelCallout(pixel);

        foreach (bool isAR in new[] { false, true })
        {
            SceneEditing.Edit(isAR ? GameScenes.AR : GameScenes.GamePlay, scene =>
            {
                Transform ui = FindRoot(scene, "UI");
                Transform popup = ui.Find("Popup");

                NeonWorld(scene, isAR);
                NeonMenu(scene, ui, popup, isAR);
                NeonHud(FindInScene<InGameUI>(scene));
                NeonSettings(popup.Find("Settings"), FindInScene<SettingsMenu>(scene));
                NeonStats(popup.Find("PlayerStats"));
                NeonGameOver(popup.Find("GameOver"));
                NeonQuitConfirm(popup.Find(QuitConfirmMarker));
                if (isAR)
                {
                    NeonARModes(scene, popup);
                    NeonARInfo(popup.Find("ARinfo"));
                    NeonScan(ui.Find("ScanFeedback"));
                }
                else
                {
                    NeonClassic(popup.Find("Difficulty"));
                    NeonArcade(scene, popup);
                }

                foreach (ClosePopupButton close in popup.GetComponentsInChildren<ClosePopupButton>(true))
                    if (close.name == "Close")
                        NeonClose(close.transform);

                ui.Find(Marker).GetComponent<Image>().color = NDim;

                ApplyPixelFont(ui, pixel, callout, FindInScene<GameFeedback>(scene));
                AddMotion(ui, popup);
            });
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[UI Redesign] Neon UI done.");
    }

    public static bool IsNeonUINeeded()
    {
        return AnySceneLacks(NeonMarker);
    }

    // ---------- Block puzzle ----------

    // Tenth step: the Zen tile becomes the block puzzle tile, and both scenes get the puzzle board.
    [MenuItem("AR Tetris/Apply Block Puzzle Mode")]
    public static void RunPuzzleMode()
    {
        ConfigureSprites();
        neon = LoadSprite("ui_neon");
        foreach (bool isAR in new[] { false, true })
        {
            SceneEditing.Edit(isAR ? GameScenes.AR : GameScenes.GamePlay, scene =>
            {
                Transform popup = FindRoot(scene, "UI").Find("Popup");
                Transform card = popup.Find(isAR ? "Difficulty" : "ArcadeSelect");
                var tile = (RectTransform)PuzzleButton(card, FindInScene<ContinueButton>(scene));
                NeonModeTile(tile, tile.anchoredPosition, tile.sizeDelta, NPink, "mode_puzzle", "mode.puzzle");

                GameObject managers = FindInScene<Managers>(scene).gameObject;
                BlockPuzzle puzzle = managers.GetComponent<BlockPuzzle>() ?? managers.AddComponent<BlockPuzzle>();
                puzzle.ghostMaterial = FindInScene<GhostPiece>(scene).material;
                EditorUtility.SetDirty(puzzle);
            });
        }
        Debug.Log("[UI Redesign] Block puzzle mode done.");
    }

    public static bool IsPuzzleModeNeeded()
    {
        return AnySceneLacks(PuzzleMarker);
    }

    // The old Zen button, renamed and wired to the block puzzle.
    private static Transform PuzzleButton(Transform card, ContinueButton target)
    {
        Transform button = card.Find(PuzzleMarker) ?? card.Find("ZenButton");
        button.name = PuzzleMarker;
        SetOnlyListener(button.GetComponent<Button>(), target.OnClickPuzzleButton);
        return button;
    }

    // ---------- Font ----------

    // Ninth step: swap the first pixel font for VT323 in both scenes, then delete it.
    [MenuItem("AR Tetris/Apply VT323 Font")]
    public static void RunPixelFontSwap()
    {
        TMP_FontAsset pixel = EnsurePixelFont();
        Material callout = EnsurePixelCallout(pixel);
        var oldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OldPixelFontAssetPath);
        var oldCallout = AssetDatabase.LoadAssetAtPath<Material>(OldPixelCalloutPath);

        foreach (string path in GameScenes.All)
        {
            SceneEditing.Edit(path, scene =>
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                    {
                        if (text.font != oldFont || oldFont == null)
                            continue;
                        bool isCallout = oldCallout != null && text.fontSharedMaterial == oldCallout;
                        UsePixelFont(text, pixel);
                        if (isCallout)
                            text.fontSharedMaterial = callout;
                    }
            });
        }
        foreach (string file in OldPixelFontFiles)
            AssetDatabase.DeleteAsset(file);
        AssetDatabase.SaveAssets();
        Debug.Log("[UI Redesign] VT323 font done.");
    }

    public static bool IsPixelFontSwapNeeded()
    {
        return System.IO.File.Exists(OldPixelFontAssetPath);
    }

    // Sizes grow once, when a text first gets this font.
    private static void UsePixelFont(TMP_Text text, TMP_FontAsset font)
    {
        if (text.font != font)
        {
            text.fontSize *= PixelFontScale;
            text.fontSizeMin *= PixelFontScale;
            text.fontSizeMax *= PixelFontScale;
        }
        text.font = font;
        text.fontSharedMaterial = font.material;
        text.fontStyle &= ~FontStyles.Bold;
        EditorUtility.SetDirty(text);
    }

    private static TMP_FontAsset EnsurePixelFont()
    {
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFontAssetPath);
        if (asset != null)
            return asset;

        AssetDatabase.ImportAsset(PixelFontPath, ImportAssetOptions.ForceSynchronousImport);
        var font = AssetDatabase.LoadAssetAtPath<Font>(PixelFontPath);
        asset = TMP_FontAsset.CreateFontAsset(font, 72, 9, GlyphRenderMode.SDFAA, 2048, 2048,
                                              AtlasPopulationMode.Dynamic, true);
        asset.name = "VT323-Regular SDF";
        AssetDatabase.CreateAsset(asset, PixelFontAssetPath);
        asset.material.name = asset.name + " Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);

        // Every glyph the game shows, baked once so the atlas never changes at runtime.
        const string vietnamese = "àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđ";
        var chars = new System.Text.StringBuilder();
        for (char c = ' '; c <= '~'; c++)
            chars.Append(c);
        chars.Append(vietnamese).Append(vietnamese.ToUpperInvariant()).Append("·×–—…“”‘’°");
        asset.TryAddCharacters(chars.ToString(), out string missing);
        if (!string.IsNullOrEmpty(missing))
            Debug.LogWarning("[UI Redesign] Pixel font lacks: " + missing);

        foreach (Texture2D atlas in asset.atlasTextures)
        {
            if (atlas == null || AssetDatabase.Contains(atlas))
                continue;
            atlas.name = asset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(atlas, asset);
        }
        asset.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        return asset;
    }

    // Outline plus a soft violet glow, for every big message during play.
    private static Material EnsurePixelCallout(TMP_FontAsset font)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(PixelCalloutPath);
        if (material == null)
        {
            material = new Material(font.material) { name = "VT323-Regular SDF Callout" };
            AssetDatabase.CreateAsset(material, PixelCalloutPath);
        }
        material.SetTexture("_MainTex", font.material.GetTexture("_MainTex"));
        material.EnableKeyword("OUTLINE_ON");
        material.SetFloat("_OutlineWidth", 0.22f);
        material.SetColor("_OutlineColor", new Color32(10, 4, 40, 255));
        material.EnableKeyword("UNDERLAY_ON");
        material.SetColor("_UnderlayColor", new Color(0.55f, 0.2f, 1f, 0.6f));
        material.SetFloat("_UnderlayOffsetX", 0f);
        material.SetFloat("_UnderlayOffsetY", 0f);
        material.SetFloat("_UnderlayDilate", 0.5f);
        material.SetFloat("_UnderlaySoftness", 0.6f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void ApplyPixelFont(Transform ui, TMP_FontAsset font, Material callout, GameFeedback feedback)
    {
        foreach (TMP_Text text in ui.GetComponentsInChildren<TMP_Text>(true))
            UsePixelFont(text, font);
        feedback.announcer.fontSharedMaterial = callout;
        feedback.scorePopup.fontSharedMaterial = callout;
    }

    // ---------- World ----------

    private static void NeonWorld(Scene scene, bool isAR)
    {
        Transform grid = isAR ? FindRoot(scene, "AR Object").Find("Grid") : FindRoot(scene, "Grid");
        foreach (SpriteRenderer cell in grid.GetComponentsInChildren<SpriteRenderer>(true))
            cell.color = isAR ? NSlotAR : NSlot;

        var effects = FindInScene<BoardEffects>(scene);
        effects.levelColors = new[] { NCyan, NViolet, NGreen, NAmber, NPink, NRed };
        Transform oldBackdrop = effects.transform.Find("MenuBackdrop");
        if (oldBackdrop != null)
            Object.DestroyImmediate(oldBackdrop.gameObject);
        EditorUtility.SetDirty(effects);

        if (isAR)
            return;

        // Starry gradient far behind the board; a camera canvas follows the camera through its zoom.
        Camera camera = FindRoot(scene, "Main Camera").GetComponent<Camera>();
        camera.backgroundColor = NBackground;
        GameObject backdrop = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == "NeonBackdrop")
                backdrop = root;
        if (backdrop == null)
        {
            backdrop = new GameObject("NeonBackdrop", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(backdrop, scene);
        }
        backdrop.layer = FindRoot(scene, "UI").gameObject.layer;
        Canvas canvas = Get<Canvas>(backdrop.transform) ?? backdrop.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = camera.farClipPlane * 0.9f;
        canvas.sortingOrder = -100;
        RectTransform image = Child(backdrop.transform, "Image");
        StretchFull(image, 0f);
        Image bg = StyleImage(image.gameObject, LoadSprite("bg_neon"), Color.white, 1f, false);
        bg.type = Image.Type.Simple;
        bg.preserveAspect = false;
    }

    // ---------- Menu ----------

    private static void NeonMenu(Scene scene, Transform ui, Transform popup, bool isAR)
    {
        buildingAR = isAR;
        var mainMenu = FindInScene<MainMenu>(scene);
        var menu = (RectTransform)ui.Find("Menu_UI");
        var menuOnly = new List<GameObject>();

        // Starry layer behind the menu (2D), with faint drifting squares.
        if (!isAR)
        {
            RectTransform shade = Child(ui, "MenuShade");
            shade.SetAsFirstSibling();
            StretchFull(shade, 200f);
            Image shadeImage = StyleImage(shade.gameObject, LoadSprite("bg_neon"), Color.white, 1f, false);
            shadeImage.type = Image.Type.Simple;
            BuildFloatingSquares(shade);
            menuOnly.Add(shade.gameObject);
        }

        // Logo in a glowing frame.
        var logo = ui.Find("Logo").GetComponent<TMP_Text>();
        Vector2 logoSize = new Vector2(940f, isAR ? 220f : 280f);
        Vector2 logoPosition = new Vector2(0f, isAR ? -110f : -170f);
        SetRect(logo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), logoPosition, logoSize);
        StyleText(logo, isAR ? 104f : 150f, Color.white, TextAlignmentOptions.Center, upper: true);
        logo.textWrappingMode = TextWrappingModes.NoWrap;
        logo.margin = new Vector4(50f, 0f, 50f, 0f);
        logo.enableVertexGradient = true;
        logo.colorGradient = new VertexGradient(Color.white, Color.white, NCyanSoft, NCyanSoft);
        RectTransform frame = Child(ui, "LogoFrame");
        frame.SetSiblingIndex(logo.transform.GetSiblingIndex());
        SetRect(frame, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), logoPosition, logoSize);
        Neon(frame, NCyan, false, 0.8f);
        menuOnly.Add(frame.gameObject);

        // Big buttons, stacked in the middle.
        // AR keeps the middle of the screen free for the board: the stack sits just above the bar.
        if (isAR)
            SetRect(menu, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 400f), new Vector2(880f, 560f));
        else
            SetRect(menu, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(880f, 900f));
        foreach (HorizontalLayoutGroup old in menu.GetComponents<HorizontalLayoutGroup>())
            Object.DestroyImmediate(old);
        var layout = Get<VerticalLayoutGroup>(menu) ?? menu.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = isAR ? 30f : 46f;
        layout.childAlignment = isAR ? TextAnchor.LowerCenter : TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        mainMenu.layout = layout;

        // Settings, profile and (AR) the guide move to a bar of tiles at the bottom.
        RectTransform bar = Child(ui, NeonMarker);
        bar.SetSiblingIndex(menu.GetSiblingIndex() + 1);
        SetRect(bar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1000f, 170f));
        var barLayout = Get<HorizontalLayoutGroup>(bar) ?? bar.gameObject.AddComponent<HorizontalLayoutGroup>();
        barLayout.spacing = 120f;
        barLayout.childAlignment = TextAnchor.MiddleCenter;
        barLayout.childControlWidth = barLayout.childControlHeight = false;
        barLayout.childForceExpandWidth = barLayout.childForceExpandHeight = false;
        menuOnly.Add(bar.gameObject);

        BarTile(menu.Find("Settings") ?? bar.Find("Settings"), bar, "icon_settings", "menu.settings", NCyan);
        BarTile(menu.Find("PlayerStat") ?? bar.Find("PlayerStat"), bar, "icon_stats", "menu.stats", NViolet);
        BarTile(ui.Find("InfoButton") ?? bar.Find("InfoButton"), bar, "icon_info", "menu.info", NCyan);

        Transform play = menu.Find("Play");
        BigButton(play, "menu.play", NCyan);
        mainMenu.playButton = play.gameObject;
        mainMenu.playLabel = play.Find("Label").GetComponent<LocalizedText>();
        if (!isAR)
        {
            var target = play.GetComponent<Button>().onClick.GetPersistentTarget(0) as ContinueButton;
            if (target == null)
                target = FindInScene<ContinueButton>(scene);

            Transform classic = MenuButton(menu, "Classic", target.OnClickClassicButton);
            Transform arcade = MenuButton(menu, "Arcade", target.OnClickArcadeButton);
            Transform ar = menu.Find("ARButton");
            if (ar == null)
            {
                ar = popup.Find("Difficulty/ARButton");
                ar.SetParent(menu, false);
            }
            BigButton(classic, "menu.classic", NCyan);
            BigButton(arcade, "menu.arcade", NViolet);
            BigButton(ar, "mode.ar", NGreen);
            classic.SetSiblingIndex(play.GetSiblingIndex() + 1);
            arcade.SetSiblingIndex(classic.GetSiblingIndex() + 1);
            ar.SetSiblingIndex(arcade.GetSiblingIndex() + 1);
            mainMenu.classicButton = classic.gameObject;
            mainMenu.arcadeButton = arcade.gameObject;
            mainMenu.arButton = ar.gameObject;
        }
        BigButton(menu.Find("Restart"), "menu.restart", NAmber);
        BigButton(menu.Find("Quit"), "menu.home", NPink);

        mainMenu.menuOnly = menuOnly.ToArray();
        EditorUtility.SetDirty(mainMenu);
    }

    private static Transform MenuButton(RectTransform menu, string name, UnityAction onClick)
    {
        RectTransform button = Child(menu, name);
        Image image = Get<Image>(button) ?? button.gameObject.AddComponent<Image>();
        Button click = Get<Button>(button) ?? button.gameObject.AddComponent<Button>();
        click.targetGraphic = image;
        SetOnlyListener(click, onClick);
        return button;
    }

    // Wide glowing button with one big label; any older icon or texts inside are hidden.
    private static void BigButton(Transform button, string key, Color color)
    {
        if (button == null)
            return;
        bool compact = buildingAR;
        ((RectTransform)button).sizeDelta = compact ? new Vector2(720f, 146f) : new Vector2(840f, 172f);
        Neon(button, color, true, 0.75f);
        foreach (Transform child in button)
            if (child.name != "Label")
                child.gameObject.SetActive(false);

        TMP_Text label = Get<TMP_Text>(button.Find("Label")) ?? NewLabel(button, "Label", key);
        SetKey(label, key);
        label.gameObject.SetActive(true);
        SetRect(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        label.rectTransform.offsetMin = new Vector2(40f, 20f);
        label.rectTransform.offsetMax = new Vector2(-40f, -20f);
        StyleText(label, compact ? 60f : 70f, Color.white, TextAlignmentOptions.Center, upper: true);
        label.textWrappingMode = TextWrappingModes.NoWrap;
    }

    // Square glowing tile with an icon and a caption underneath.
    private static void BarTile(Transform button, Transform bar, string icon, string key, Color color)
    {
        if (button == null)
            return;
        button.SetParent(bar, false);
        SetRect((RectTransform)button, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 170f));
        Neon(button, color, true, 1f);
        StyleIcon(button.Find("Image"), icon, 84f);
        button.Find("Image").GetComponent<Image>().color = color;

        TMP_Text caption = Get<TMP_Text>(button.Find("Caption")) ?? NewLabel(button, "Caption", key);
        SetKey(caption, key);
        SetRect(caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(300f, 60f));
        StyleText(caption, 36f, Color.white, TextAlignmentOptions.Center, upper: true);
        caption.textWrappingMode = TextWrappingModes.NoWrap;
    }

    private static void BuildFloatingSquares(RectTransform shade)
    {
        RectTransform area = Child(shade, "Squares");
        StretchFull(area, 0f);
        var floating = Get<FloatingBlocks>(area) ?? area.gameObject.AddComponent<FloatingBlocks>();
        var random = new System.Random(11);
        Color[] colors = { NCyan, NViolet, NBlue, NViolet };
        var blocks = new RectTransform[12];
        for (int i = 0; i < blocks.Length; i++)
        {
            RectTransform block = Child(area, "Square" + i);
            float size = 90f + (float)random.NextDouble() * 140f;
            SetRect(block, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-560f + (float)random.NextDouble() * 1120f, -1150f + (float)random.NextDouble() * 2300f),
                    new Vector2(size, size));
            Color c = colors[i % colors.Length];
            c.a = 0.10f + (float)random.NextDouble() * 0.08f;
            Image image = StyleImage(block.gameObject, LoadSprite("ui_cell"), c, 1f, false);
            image.type = Image.Type.Simple;
            blocks[i] = block;
        }
        floating.blocks = blocks;
        floating.speed = 40f;
        EditorUtility.SetDirty(floating);
    }

    // ---------- HUD ----------

    private static void NeonHud(InGameUI inGame)
    {
        RectTransform hud = inGame.hud;
        foreach (string name in new[] { "ScoreCard", "BestCard" })
        {
            Transform card = hud.Find(name);
            Neon(card, NCyan, true, 1.2f);
            foreach (TMP_Text text in card.GetComponentsInChildren<TMP_Text>(true))
                text.color = text == inGame.score || text == inGame.highScore ? Color.white : NMuted;
        }
        inGame.score.fontSizeMax = 60f;
        inGame.highScore.fontSizeMax = 60f;
        foreach (string name in new[] { "NextCard", HoldMarker })
        {
            Transform card = hud.Find(name);
            Neon(card, NViolet, false, 1.2f);
            foreach (TMP_Text text in card.GetComponentsInChildren<TMP_Text>(true))
                text.color = NMuted;
        }
        Transform pause = hud.Find("Pause");
        Neon(pause, NCyan, true, 1.3f);
        pause.Find("Image").GetComponent<Image>().color = NCyan;
        EditorUtility.SetDirty(inGame);
    }

    // ---------- Popups ----------

    private static void NeonCard(Transform card, Vector2 size, Color color)
    {
        SetRect((RectTransform)card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        Neon(card, color, true, 0.85f);
    }

    private static void NeonTitle(TMP_Text title, Color color, float size = 58f)
    {
        SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -56f), new Vector2(-260f, 100f));
        StyleText(title, size, color, TextAlignmentOptions.Center, upper: true);
    }

    private static void NeonClose(Transform close)
    {
        SetRect((RectTransform)close, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -34f), new Vector2(110f, 110f));
        Neon(close, NPink, false, 1.3f);
        Image icon = close.Find("Image").GetComponent<Image>();
        ((RectTransform)icon.transform).sizeDelta = new Vector2(44f, 44f);
        icon.color = NPink;
    }

    private static void NeonSettings(Transform settings, SettingsMenu menu)
    {
        NeonCard(settings, new Vector2(940f, 660f), NViolet);
        NeonTitle(settings.Find("Title").GetComponent<TMP_Text>(), Color.white);

        Transform vibration = settings.Find("Vibration");
        Transform blocks = settings.Find("Blocks");
        if (blocks == null)
        {
            blocks = CloneTile(vibration, "Blocks");
            blocks.SetSiblingIndex(vibration.GetSiblingIndex() + 1);
        }
        SetKey(blocks.Find("Caption").GetComponent<TMP_Text>(), "settings.blocks.3d");
        SetOnlyListener(blocks.GetComponent<Button>(), menu.ToggleBlockStyle);
        menu.blocks3DIcon = blocks.Find("Image").gameObject;
        menu.blocks2DIcon = blocks.Find("Image (1)").gameObject;
        menu.blocksLabel = blocks.Find("Caption").GetComponent<LocalizedText>();

        const float Step = 215f;
        NeonTile(settings.Find("Sound"), -1.5f * Step, NBlue, "icon_sound", "icon_sound_off");
        NeonTile(vibration, -0.5f * Step, NCyan, "icon_vibrate", "icon_vibrate_off");
        NeonTile(blocks, 0.5f * Step, NGreen, "icon_block3d", "icon_block2d");
        blocks.Find("Image").gameObject.SetActive(true);
        blocks.Find("Image (1)").gameObject.SetActive(false);

        Transform language = settings.Find("Language");
        NeonTile(language, 1.5f * Step, NViolet, null, null);
        Transform globe = language.Find("Globe");
        StyleIcon(globe, "icon_language", 80f);
        globe.GetComponent<Image>().color = NViolet;
        ((RectTransform)globe).anchoredPosition = new Vector2(0f, 22f);
        var code = language.Find("Code").GetComponent<TMP_Text>();
        SetRect(code.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -48f), new Vector2(150f, 50f));
        StyleText(code, 40f, NViolet, TextAlignmentOptions.Center);
        EditorUtility.SetDirty(menu);
    }

    // Settings tile: glowing square, one or two state icons, caption below.
    private static void NeonTile(Transform tile, float x, Color color, string onIcon, string offIcon)
    {
        SetRect((RectTransform)tile, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 20f), new Vector2(180f, 180f));
        Neon(tile, color, true, 1f);
        if (onIcon != null)
        {
            StyleIcon(tile.Find("Image"), onIcon, 96f);
            tile.Find("Image").GetComponent<Image>().color = color;
        }
        Transform off = tile.Find("Image (1)");
        if (offIcon != null && off != null)
        {
            bool shown = off.gameObject.activeSelf;
            StyleIcon(off, offIcon, 96f);
            off.GetComponent<Image>().color = color;
            off.gameObject.SetActive(shown);
        }
        var caption = Get<TMP_Text>(tile.Find("Caption"));
        if (caption != null)
        {
            SetRect(caption.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(210f, 110f));
            StyleText(caption, 32f, Color.white, TextAlignmentOptions.Center);
        }
    }

    private static void NeonStats(Transform stats)
    {
        NeonCard(stats, new Vector2(940f, 680f), NViolet);
        NeonTitle(stats.Find("Title").GetComponent<TMP_Text>(), Color.white);
        foreach (TMP_Text label in stats.Find("1stColumn").GetComponentsInChildren<TMP_Text>(true))
            StyleText(label, 36f, NMuted, TextAlignmentOptions.MidlineLeft);
        foreach (TMP_Text value in stats.Find("2ndColumn").GetComponentsInChildren<TMP_Text>(true))
            StyleText(value, 44f, Color.white, TextAlignmentOptions.MidlineRight);
        Transform trash = stats.Find("Trash");
        if (trash != null)
        {
            SetRect((RectTransform)trash, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(120f, 120f));
            Neon(trash, NRed, true, 1.3f);
            trash.Find("Image").GetComponent<Image>().color = NRed;
        }
    }

    private static void NeonGameOver(Transform gameOver)
    {
        NeonCard(gameOver, new Vector2(940f, 800f), NViolet);
        NeonTitle(gameOver.Find("GameOverText").GetComponent<TMP_Text>(), NPink, 76f);
        StyleText(gameOver.Find("ScoreCaption").GetComponent<TMP_Text>(), 34f, NMuted, TextAlignmentOptions.Center, upper: true);
        StyleText(gameOver.Find("Score").GetComponent<TMP_Text>(), 140f, NCyan, TextAlignmentOptions.Center);

        foreach ((string name, Color color, float x) in new[] { ("RestartButton", NAmber, -130f), ("HomeButton", NCyan, 130f) })
        {
            Transform button = gameOver.Find(name);
            SetRect((RectTransform)button, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -225f), new Vector2(210f, 210f));
            Neon(button, color, true, 0.9f);
            Image icon = button.Find("Image").GetComponent<Image>();
            ((RectTransform)icon.transform).sizeDelta = new Vector2(100f, 100f);
            icon.color = color;
        }
    }

    private static void NeonQuitConfirm(Transform card)
    {
        NeonCard(card, new Vector2(940f, 680f), NViolet);
        NeonTitle(card.Find("Title").GetComponent<TMP_Text>(), Color.white);
        TMP_Text message = card.Find("Message").GetComponent<TMP_Text>();
        SetRect(message.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(760f, 180f));
        StyleText(message, 38f, NMuted, TextAlignmentOptions.Center);

        foreach ((string name, Color color, float x) in new[] { ("StayButton", NCyan, -205f), ("LeaveButton", NRed, 205f) })
        {
            Transform button = card.Find(name);
            SetRect((RectTransform)button, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -190f), new Vector2(380f, 160f));
            Neon(button, color, true, 0.9f);
            StyleText(button.Find("Label").GetComponent<TMP_Text>(), 52f, Color.white, TextAlignmentOptions.Center, upper: true);
        }
    }

    private static void NeonARInfo(Transform info)
    {
        NeonCard(info, new Vector2(940f, 880f), NViolet);
        NeonTitle(info.Find("Title").GetComponent<TMP_Text>(), Color.white);
        foreach (TMP_Text row in info.Find("1stColumn").GetComponentsInChildren<TMP_Text>(true))
            StyleText(row, 36f, Color.white, TextAlignmentOptions.MidlineLeft);
    }

    private static void NeonScan(Transform scan)
    {
        Neon(scan.Find("ScanHint"), NCyan, true, 1f);
        Neon(scan.Find("Toast"), NGreen, true, 1f);
    }

    // ---------- Mode select ----------

    // 2D Classic card: Easy, Normal, Hard.
    private static void NeonClassic(Transform card)
    {
        NeonCard(card, new Vector2(940f, 640f), NCyan);
        TMP_Text title = card.Find("Title").GetComponent<TMP_Text>();
        NeonTitle(title, Color.white);
        SetKey(title, "mode.classic.title");

        Transform easy = card.Find("EasyButton");
        Transform normal = card.Find("NormalButton") ?? CloneNormal(easy);
        normal.SetSiblingIndex(easy.GetSiblingIndex() + 1);
        ModeRow(new[] { easy, normal, card.Find("HardButton") }, new[] { NGreen, NBlue, NAmber },
                new[] { "mode_easy", "mode_sprint", "mode_hard" }, new[] { "mode.easy", "mode.normal", "mode.hard" }, -40f);
    }

    private static Transform CloneNormal(Transform easy)
    {
        var target = easy.GetComponent<Button>().onClick.GetPersistentTarget(0) as ContinueButton;
        if (target == null)
            throw new System.Exception("[UI Redesign] Easy button has no ContinueButton listener");
        GameObject copy = Object.Instantiate(easy.gameObject, easy.parent);
        copy.name = "NormalButton";
        SetOnlyListener(copy.GetComponent<Button>(), target.OnClickContinueNormalButton);
        return copy.transform;
    }

    // 2D Arcade card: Sprint and Zen, moved over from the old single card.
    private static void NeonArcade(Scene scene, Transform popup)
    {
        Transform classic = popup.Find("Difficulty");
        RectTransform card = Child(popup, "ArcadeSelect");
        card.SetSiblingIndex(classic.GetSiblingIndex() + 1);
        NeonCard(card, new Vector2(940f, 640f), NViolet);
        TMP_Text title = Get<TMP_Text>(card.Find("Title")) ?? NewLabel(card, "Title", "mode.arcade.title");
        NeonTitle(title, Color.white);

        Transform sprint = card.Find(SprintMarker) ?? classic.Find(SprintMarker);
        Transform puzzle = card.Find(PuzzleMarker) ?? card.Find("ZenButton") ?? classic.Find(PuzzleMarker) ?? classic.Find("ZenButton");
        sprint.SetParent(card, false);
        puzzle.SetParent(card, false);
        puzzle = PuzzleButton(card, FindInScene<ContinueButton>(scene));
        ModeRow(new[] { sprint, puzzle }, new[] { NViolet, NPink }, new[] { "mode_sprint", "mode_puzzle" },
                new[] { "mode.sprint", "mode.puzzle" }, -40f);

        if (card.Find("Close") == null)
            AddCloseButton(card);
        card.Find("Close").SetAsLastSibling();
        card.gameObject.SetActive(false);

        var popUps = FindInScene<PopUp>(scene);
        popUps.arcadePopUp = card.gameObject;
        EditorUtility.SetDirty(popUps);
    }

    // AR card: Classic difficulties on top, Arcade modes below.
    private static void NeonARModes(Scene scene, Transform popup)
    {
        var target = FindInScene<ContinueButton>(scene);
        Transform card = popup.Find("Difficulty");
        NeonCard(card, new Vector2(940f, 1010f), NCyan);
        NeonTitle(card.Find("Title").GetComponent<TMP_Text>(), Color.white);

        Transform normal = card.Find("NormalButton") ??
                           ARModeButton((RectTransform)card, "NormalButton", "mode.normal", target.OnClickContinueNormalButton);
        normal.SetSiblingIndex(card.Find("EasyButton").GetSiblingIndex() + 1);

        SectionLabel(card, "ClassicLabel", "menu.classic", 300f);
        ModeRow(new[] { card.Find("EasyButton"), normal, card.Find("HardButton") }, new[] { NGreen, NBlue, NAmber },
                new[] { "mode_easy", "mode_sprint", "mode_hard" }, new[] { "mode.easy", "mode.normal", "mode.hard" }, 110f);
        SectionLabel(card, "ArcadeLabel", "menu.arcade", -78f);
        ModeRow(new[] { card.Find(SprintMarker), PuzzleButton(card, target) }, new[] { NViolet, NPink },
                new[] { "mode_sprint", "mode_puzzle" }, new[] { "mode.sprint", "mode.puzzle" }, -270f);
        card.Find("Close").SetAsLastSibling();
    }

    private static void SectionLabel(Transform card, string name, string key, float y)
    {
        TMP_Text label = Get<TMP_Text>(card.Find(name)) ?? NewLabel(card, name, key);
        SetRect(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(800f, 50f));
        StyleText(label, 34f, NMuted, TextAlignmentOptions.Center, upper: true);
    }

    // Tiles side by side, centred; y is the row centre.
    private static void ModeRow(Transform[] tiles, Color[] colors, string[] icons, string[] keys, float y)
    {
        float width = tiles.Length == 3 ? 272f : 390f;
        const float Gap = 24f;
        float start = -(tiles.Length - 1) * (width + Gap) * 0.5f;
        for (int i = 0; i < tiles.Length; i++)
            NeonModeTile(tiles[i], new Vector2(start + i * (width + Gap), y), new Vector2(width, 310f), colors[i], icons[i], keys[i]);
    }

    private static void NeonModeTile(Transform button, Vector2 position, Vector2 size, Color color, string icon, string key)
    {
        SetRect((RectTransform)button, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
        Neon(button, color, true, 1f);

        RectTransform badge = Child(button, ModeIconMarker);
        badge.SetAsFirstSibling();
        SetRect(badge, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(110f, 110f));
        StyleImage(badge.gameObject, null, Color.clear, 1f, false);
        RectTransform glyph = Child(badge, "Glyph");
        StyleIcon(glyph, "icon_" + icon, 100f);
        glyph.GetComponent<Image>().color = color;

        TMP_Text[] texts = button.GetComponentsInChildren<TMP_Text>(true);
        SetKey(texts[0], key);
        SetKey(texts[1], key + ".desc");
        SetRect(texts[0].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(-30f, 60f));
        SetRect(texts[1].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -206f), new Vector2(-28f, 88f));
        StyleText(texts[0], 46f, Color.white, TextAlignmentOptions.Center, upper: true);
        StyleText(texts[1], 28f, NMuted, TextAlignmentOptions.Center);
        texts[1].lineSpacing = -12f;
        texts[1].textWrappingMode = TextWrappingModes.Normal;
        texts[1].overflowMode = TextOverflowModes.Overflow;
        texts[0].textWrappingMode = TextWrappingModes.NoWrap;
    }

    // ---------- Helpers ----------

    // Glowing outline (and dark tinted fill) in the given colour.
    private static Image Neon(Transform t, Color color, bool fill, float corners)
    {
        return StyleImage(t.gameObject, fill ? neon : neonLine, color, corners, Get<Button>(t) != null);
    }

    private static void StretchFull(RectTransform rect, float bleed)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(-bleed, -bleed);
        rect.offsetMax = new Vector2(bleed, bleed);
        rect.localScale = Vector3.one;
    }
}
