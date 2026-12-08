using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One-off redesign of both scenes: dark modern theme, crisp high-res sprites, a top HUD bar,
// card popups with close buttons and a modal dimmer, and the AR scanning UI.
// Everything is created as regular scene objects, so it can be tweaked in the Inspector afterwards.
public static partial class UIRedesign
{
    private const string SpriteFolder = "Assets/Tetris Template/Sprites/UI/";
    private const string MaterialFolder = "Assets/Tetris Template/Materials";
    private const string PlaneMaterialPath = MaterialFolder + "/ARPlane.mat";
    private const string PlanePrefabPath = "Assets/AR Default Plane.prefab";
    private const string Marker = "ModalBlocker";
    private const string HoldMarker = "HoldCard";
    private const string FeedbackMarker = "GameFeedback";
    private const string SprintMarker = "SprintButton";
    private const string ModeIconMarker = "ModeIcon";
    private const string QuitConfirmMarker = "QuitConfirm";
    private const string PolishMarker = "BoardEffects";
    private const string CalloutMaterialPath = "Assets/Tetris Template/Font/Baloo2-Bold SDF Callout.mat";
    private const string GhostMaterialPath = MaterialFolder + "/BlockGhost.mat";

    // ---------- Theme ----------
    private static readonly Color Background = Hex(0x0B1220);
    private static readonly Color Slot = Hex(0x1A2436);
    private static readonly Color SlotAR = Hex(0x1A2436, 0.7f);
    private static readonly Color Card = Hex(0x172033);
    private static readonly Color CardAR = Hex(0x111827, 0.92f);
    private static readonly Color Dim = Hex(0x020617, 0.72f);
    private static readonly Color Text = Hex(0xF1F5F9);
    private static readonly Color Muted = Hex(0x94A3B8);
    private static readonly Color Accent = Hex(0x38BDF8);
    private static readonly Color Green = Hex(0x22C55E);
    private static readonly Color Amber = Hex(0xF59E0B);
    private static readonly Color Blue = Hex(0x3B82F6);
    private static readonly Color Purple = Hex(0x8B5CF6);
    private static readonly Color Cyan = Hex(0x06B6D4);
    private static readonly Color Red = Hex(0xEF4444);
    private static readonly Color Slate = Hex(0x334155);
    private static readonly Color SlateLight = Hex(0x64748B);
    private static readonly Color Subtle = new Color(1f, 1f, 1f, 0.08f);
    private static readonly Color Outline = new Color(1f, 1f, 1f, 0.16f);

    // Sliced sprite corner scale: higher = smaller corner radius.
    private const float CardCorners = 1.3f;
    private const float ButtonCorners = 1.6f;

    private static Sprite rounded, roundedOutline;

    [MenuItem("AR Tetris/Apply UI Redesign")]
    public static void Run()
    {
        ConfigureSprites();
        rounded = LoadSprite("ui_rounded");
        roundedOutline = LoadSprite("ui_rounded_outline");
        Material planeMaterial = EnsurePlaneMaterial();
        StylePlanePrefab(planeMaterial);
        SetAntiAliasing(4);

        SceneEditing.Edit(GameScenes.GamePlay, scene => Redesign(scene, false, planeMaterial));
        SceneEditing.Edit(GameScenes.AR, scene => Redesign(scene, true, planeMaterial));
        AssetDatabase.SaveAssets();
        Debug.Log("[UI Redesign] Done.");
    }

    public static bool IsNeeded()
    {
        return AnySceneLacks(Marker);
    }

    // Second step for scenes redesigned before hold/ghost existed: rebuilds the HUD
    // (adds the Hold card) and adds the landing ghost.
    [MenuItem("AR Tetris/Apply Hold And Ghost UI")]
    public static void RunGameplayUI()
    {
        rounded = LoadSprite("ui_rounded");
        roundedOutline = LoadSprite("ui_rounded_outline");
        Material ghost = EnsureGhostMaterial();

        foreach (bool isAR in new[] { false, true })
        {
            SceneEditing.Edit(isAR ? GameScenes.AR : GameScenes.GamePlay, scene =>
            {
                var inGame = FindInScene<InGameUI>(scene);
                BuildHud(FindRoot(scene, "UI"), inGame, isAR);
                BuildGhost(scene, ghost);
                EditorUtility.SetDirty(inGame);
            });
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[UI Redesign] Hold and ghost UI done.");
    }

    // Third step: line clear effects, floating points, announcer and the vibration setting.
    [MenuItem("AR Tetris/Apply Effects UI")]
    public static void RunEffectsUI()
    {
        AssetDatabase.Refresh();
        ConfigureSprites();
        rounded = LoadSprite("ui_rounded");
        roundedOutline = LoadSprite("ui_rounded_outline");

        foreach (bool isAR in new[] { false, true })
        {
            SceneEditing.Edit(isAR ? GameScenes.AR : GameScenes.GamePlay, scene =>
            {
                Transform ui = FindRoot(scene, "UI");
                var menu = FindInScene<SettingsMenu>(scene);
                StyleSettings(ui.Find("Popup/Settings"), menu, isAR);
                BuildFeedback(scene, ui);
            });
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[UI Redesign] Effects UI done.");
    }

    // Fourth step: Sprint and Zen buttons in mode selection, sprint results on the game over card.
    [MenuItem("AR Tetris/Apply Play Modes UI")]
    public static void RunModesUI()
    {
        rounded = LoadSprite("ui_rounded");
        roundedOutline = LoadSprite("ui_rounded_outline");

        foreach (bool isAR in new[] { false, true })
        {
            SceneEditing.Edit(isAR ? GameScenes.AR : GameScenes.GamePlay, scene =>
            {
                Transform popup = FindRoot(scene, "UI").Find("Popup");
                StyleGameOver(popup.Find("GameOver"), isAR);
                if (!isAR)
                    StyleModeSelect(popup.Find("Difficulty"));
                else
                    BuildARModeSelect(scene, popup);
            });
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[UI Redesign] Play modes UI done.");
    }

    // Fifth step: icon tiles for the play modes and a globe on the language setting.
    // The icon sprites themselves are replaced in place, so other buttons update on their own.
    [MenuItem("AR Tetris/Apply Mode Icons UI")]
    public static void RunIconsUI()
    {
        ConfigureSprites();
        rounded = LoadSprite("ui_rounded");
        roundedOutline = LoadSprite("ui_rounded_outline");

        foreach (bool isAR in new[] { false, true })
        {
            SceneEditing.Edit(isAR ? GameScenes.AR : GameScenes.GamePlay, scene =>
            {
                Transform popup = FindRoot(scene, "UI").Find("Popup");
                if (isAR)
                    BuildARModeSelect(scene, popup);
                else
                    StyleModeSelect(popup.Find("Difficulty"));
                StyleLanguageTile(popup.Find("Settings/Language"));
            });
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[UI Redesign] Mode icons UI done.");
    }

    // Sixth step: confirmation card before leaving a paused game.
    [MenuItem("AR Tetris/Apply Quit Confirmation UI")]
    public static void RunQuitConfirmUI()
    {
        rounded = LoadSprite("ui_rounded");
        roundedOutline = LoadSprite("ui_rounded_outline");

        foreach (bool isAR in new[] { false, true })
            SceneEditing.Edit(isAR ? GameScenes.AR : GameScenes.GamePlay,
                              scene => BuildQuitConfirm(scene, FindRoot(scene, "UI").Find("Popup"), isAR));
        AssetDatabase.SaveAssets();
        Debug.Log("[UI Redesign] Quit confirmation UI done.");
    }

    // Seventh step: squarer look and motion. Board frame, drop trails, danger zone, menu backdrop,
    // AR base plate, button press and popup animations, and one text style for all callouts.
    [MenuItem("AR Tetris/Apply Polish UI")]
    public static void RunPolishUI()
    {
        ConfigureSprites();
        rounded = LoadSprite("ui_rounded");
        roundedOutline = LoadSprite("ui_rounded_outline");
        Material callout = EnsureCalloutMaterial();

        foreach (bool isAR in new[] { false, true })
        {
            SceneEditing.Edit(isAR ? GameScenes.AR : GameScenes.GamePlay, scene =>
            {
                Transform ui = FindRoot(scene, "UI");
                Transform popup = ui.Find("Popup");
                Transform grid = isAR ? FindRoot(scene, "AR Object").Find("Grid") : FindRoot(scene, "Grid");

                foreach (SpriteRenderer cell in grid.GetComponentsInChildren<SpriteRenderer>(true))
                    cell.sprite = LoadSprite("ui_cell");
                BuildBoardEffects(scene, grid, isAR);

                if (isAR)
                    BuildARModeSelect(scene, popup);
                else
                    StyleModeSelect(popup.Find("Difficulty"));

                var feedback = FindInScene<GameFeedback>(scene);
                feedback.announcer.fontSharedMaterial = callout;
                feedback.scorePopup.fontSharedMaterial = callout;

                AddMotion(ui, popup);
            });
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[UI Redesign] Polish UI done.");
    }

    public static bool IsPolishUINeeded()
    {
        return AnySceneLacks(PolishMarker);
    }

    // Outline plus a soft drop shadow, shared by every big message.
    private static Material EnsureCalloutMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(CalloutMaterialPath);
        if (material == null)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Tetris Template/Font/Baloo2-Bold SDF.asset");
            material = new Material(font.material) { name = "Baloo2-Bold SDF Callout" };
            AssetDatabase.CreateAsset(material, CalloutMaterialPath);
        }
        material.EnableKeyword("OUTLINE_ON");
        material.SetFloat("_OutlineWidth", 0.2f);
        material.SetColor("_OutlineColor", new Color32(2, 6, 23, 255));
        material.EnableKeyword("UNDERLAY_ON");
        material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.55f));
        material.SetFloat("_UnderlayOffsetX", 0f);
        material.SetFloat("_UnderlayOffsetY", -0.8f);
        material.SetFloat("_UnderlayDilate", 0.2f);
        material.SetFloat("_UnderlaySoftness", 0.35f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void AddMotion(Transform ui, Transform popup)
    {
        foreach (Button button in ui.GetComponentsInChildren<Button>(true))
            if (Get<PressScale>(button.transform) == null)
                button.gameObject.AddComponent<PressScale>();

        foreach (string card in new[] { "Settings", "PlayerStats", "GameOver", "Difficulty", "ArcadeSelect", "ARinfo", QuitConfirmMarker })
        {
            Transform t = popup.Find(card);
            if (t != null && Get<PopupAnimator>(t) == null)
                t.gameObject.AddComponent<PopupAnimator>();
        }
        Transform blocker = ui.Find(Marker);
        if (blocker != null)
        {
            var fade = Get<PopupAnimator>(blocker) ?? blocker.gameObject.AddComponent<PopupAnimator>();
            fade.fadeOnly = true;
        }
    }

    private static void BuildBoardEffects(Scene scene, Transform grid, bool isAR)
    {
        Transform parent = grid.parent;
        GameObject root = parent != null ? parent.Find(PolishMarker)?.gameObject : null;
        if (root == null)
            foreach (GameObject r in scene.GetRootGameObjects())
                if (r.name == PolishMarker)
                    root = r;
        if (root == null)
        {
            root = new GameObject(PolishMarker);
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.SetParent(parent, false);
        }
        root.transform.localPosition = Vector3.zero;
        root.transform.localRotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        var effects = Get<BoardEffects>(root.transform) ?? root.AddComponent<BoardEffects>();
        effects.grid = grid;
        Material lineMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        float z = grid.position.z;

        // Only the visible rows have cells switched on (the rows above are where shapes appear).
        float top = float.MinValue;
        foreach (SpriteRenderer cell in grid.GetComponentsInChildren<SpriteRenderer>(true))
            if (ShownUnder(cell.transform, grid))
                top = Mathf.Max(top, root.transform.InverseTransformPoint(cell.transform.position).y);
        top = top > float.MinValue ? Mathf.Round(top) : 19f;
        effects.dangerRow = (int)top - 3;

        // Thin frame plus a wide soft glow, both around the visible cells.
        Vector3[] corners =
        {
            new Vector3(-0.5f, -0.5f, z), new Vector3(9.5f, -0.5f, z), new Vector3(9.5f, top + 0.5f, z), new Vector3(-0.5f, top + 0.5f, z),
        };
        effects.frameGlow = Line(root.transform, "FrameGlow", lineMaterial, 0.34f, new Color(1f, 1f, 1f, 0.12f), corners, true, -2);
        effects.frame = Line(root.transform, "Frame", lineMaterial, 0.1f, Color.white, corners, true, -1);

        effects.trails = new LineRenderer[4];
        for (int i = 0; i < 4; i++)
        {
            LineRenderer trail = Line(root.transform, "Trail" + i, lineMaterial, 0.82f, Color.white,
                                      new[] { Vector3.zero, Vector3.down }, false, 2);
            trail.enabled = false;
            effects.trails[i] = trail;
        }

        // The top five visible rows light up red from the top down.
        SpriteRenderer danger = SpriteChild(root.transform, "Danger", "fx_fade", new Color(0.94f, 0.27f, 0.27f, 0f), 1);
        Vector2 fadeSize = danger.sprite.bounds.size;
        danger.transform.localPosition = new Vector3(4.5f, top - 2f, z - 0.01f);
        danger.transform.localScale = new Vector3(10f / fadeSize.x, 5f / fadeSize.y, 1f);
        danger.enabled = false;
        effects.danger = danger;

        if (isAR)
        {
            // Soft light pool on the surface the board stands on.
            SpriteRenderer plate = SpriteChild(root.transform, "BasePlate", "fx_glow", new Color(0.22f, 0.74f, 0.97f, 0.35f), -5);
            Vector2 glowSize = plate.sprite.bounds.size;
            plate.transform.localPosition = new Vector3(4.5f, -0.55f, z);
            plate.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            plate.transform.localScale = new Vector3(16f / glowSize.x, 6f / glowSize.y, 1f);
        }
        EditorUtility.SetDirty(effects);
    }

    // Active itself and in every parent up to (not including) the root.
    private static bool ShownUnder(Transform t, Transform root)
    {
        for (; t != null && t != root; t = t.parent)
            if (!t.gameObject.activeSelf)
                return false;
        return true;
    }

    private static LineRenderer Line(Transform parent, string name, Material material, float width, Color color,
                                     Vector3[] points, bool loop, int order)
    {
        Transform t = parent.Find(name);
        if (t == null)
        {
            t = new GameObject(name).transform;
            t.SetParent(parent, false);
        }
        LineRenderer line = Get<LineRenderer>(t) ?? t.gameObject.AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.useWorldSpace = false;
        line.loop = loop;
        line.positionCount = points.Length;
        line.SetPositions(points);
        line.widthMultiplier = width;
        line.startColor = line.endColor = color;
        line.numCornerVertices = 0;
        line.numCapVertices = 0;
        line.alignment = LineAlignment.TransformZ;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.sortingOrder = order;
        return line;
    }

    private static SpriteRenderer SpriteChild(Transform parent, string name, string sprite, Color color, int order)
    {
        Transform t = parent.Find(name);
        if (t == null)
        {
            t = new GameObject(name).transform;
            t.SetParent(parent, false);
        }
        SpriteRenderer renderer = Get<SpriteRenderer>(t) ?? t.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite(sprite);
        renderer.color = color;
        renderer.sortingOrder = order;
        return renderer;
    }

    public static bool IsQuitConfirmUINeeded()
    {
        return AnySceneLacks(QuitConfirmMarker);
    }

    public static bool IsIconsUINeeded()
    {
        return AnySceneLacks(ModeIconMarker);
    }

    public static bool IsModesUINeeded()
    {
        return AnySceneLacks(SprintMarker);
    }

    public static bool IsEffectsUINeeded()
    {
        return AnySceneLacks(FeedbackMarker);
    }

    public static bool IsGameplayUINeeded()
    {
        return AnySceneLacks(HoldMarker);
    }

    private static bool AnySceneLacks(string objectName)
    {
        foreach (string path in GameScenes.All)
            if (!File.ReadAllText(path).Contains("m_Name: " + objectName))
                return true;
        return false;
    }

    // ---------- Assets ----------

    private static void ConfigureSprites()
    {
        AssetDatabase.Refresh();
        foreach (string file in Directory.GetFiles(SpriteFolder, "*.png"))
        {
            string path = file.Replace('\\', '/');
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                importer = (TextureImporter)AssetImporter.GetAtPath(path);
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = Path.GetFileName(path) == "ui_cell.png" ? 128f : 100f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            string fileName = Path.GetFileName(path);
            importer.maxTextureSize = fileName.StartsWith("bg_") ? 2048 : 512;
            importer.spriteBorder = fileName.StartsWith("ui_rounded") ? new Vector4(80f, 80f, 80f, 80f)
                : fileName.StartsWith("ui_neon") ? new Vector4(48f, 48f, 48f, 48f)
                : Vector4.zero;
            importer.SaveAndReimport();
        }
    }

    private static Sprite LoadSprite(string name)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + name + ".png");
        if (sprite == null)
            throw new System.Exception("[UI Redesign] Missing sprite " + name);
        return sprite;
    }

    private static Material EnsurePlaneMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(PlaneMaterialPath);
        if (material != null)
            return material;

        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/Tetris Template", "Materials");

        material = new Material(Shader.Find("Sprites/Default")) { color = Hex(0x38BDF8, 0.28f) };
        AssetDatabase.CreateAsset(material, PlaneMaterialPath);
        return material;
    }

    // Standard shader in Fade mode, tinted per shape by GhostPiece.
    private static Material EnsureGhostMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(GhostMaterialPath);
        if (material != null)
            return material;

        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/Tetris Template", "Materials");

        material = new Material(Shader.Find("Standard")) { name = "BlockGhost" };
        material.SetFloat("_Mode", 2f);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.SetFloat("_Glossiness", 0.3f);
        material.DisableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        material.color = new Color(1f, 1f, 1f, 0.3f);
        AssetDatabase.CreateAsset(material, GhostMaterialPath);
        return material;
    }

    // Scene object that draws where the falling shape will land.
    private static void BuildGhost(Scene scene, Material material)
    {
        GhostPiece ghost = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.TryGetComponent(out ghost))
                break;

        if (ghost == null)
        {
            var go = new GameObject("Ghost");
            SceneManager.MoveGameObjectToScene(go, scene);
            ghost = go.AddComponent<GhostPiece>();
        }
        ghost.material = material;
        EditorUtility.SetDirty(ghost);
    }

    // Detected planes: translucent theme colour instead of the orange debug look.
    private static void StylePlanePrefab(Material material)
    {
        GameObject prefab = PrefabUtility.LoadPrefabContents(PlanePrefabPath);
        try
        {
            if (prefab.TryGetComponent(out MeshRenderer meshRenderer))
                meshRenderer.sharedMaterial = material;
            if (prefab.TryGetComponent(out LineRenderer line))
            {
                line.startColor = line.endColor = Accent;
                line.widthMultiplier = 0.006f;
            }
            PrefabUtility.SaveAsPrefabAsset(prefab, PlanePrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefab);
        }
    }

    private static void SetAntiAliasing(int samples)
    {
        Object settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
        var so = new SerializedObject(settings);
        SerializedProperty levels = so.FindProperty("m_QualitySettings");
        for (int i = 0; i < levels.arraySize; i++)
            levels.GetArrayElementAtIndex(i).FindPropertyRelative("antiAliasing").intValue = samples;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Scenes ----------

    private static void Redesign(Scene scene, bool isAR, Material planeMaterial)
    {
        Transform ui = FindRoot(scene, "UI");
        var uiManager = FindInScene<UIManager>(scene);
        var inGame = FindInScene<InGameUI>(scene);
        var mainMenu = FindInScene<MainMenu>(scene);

        StyleWorld(scene, isAR);
        SetCanvas(ui);
        BuildMenu(ui, mainMenu, isAR);
        BuildHud(ui, inGame, isAR);
        BuildGhost(scene, EnsureGhostMaterial());
        Transform popup = ui.Find("Popup");
        FlattenPopupCanvases(popup);
        uiManager.modalBlocker = BuildModalBlocker(ui, popup);

        StyleSettings(popup.Find("Settings"), FindInScene<SettingsMenu>(scene), isAR);
        StyleStats(popup.Find("PlayerStats"), isAR);
        StyleGameOver(popup.Find("GameOver"), isAR);
        if (!isAR)
            StyleModeSelect(popup.Find("Difficulty"));
        else
        {
            StyleARInfo(popup.Find("ARinfo"));
            BuildARModeSelect(scene, popup);
        }

        BuildQuitConfirm(scene, popup, isAR);
        if (isAR)
            BuildScanFeedback(scene, ui, planeMaterial);
        BuildFeedback(scene, ui);

        EditorUtility.SetDirty(uiManager);
        EditorUtility.SetDirty(inGame);
        EditorUtility.SetDirty(mainMenu);
    }

    private static void StyleWorld(Scene scene, bool isAR)
    {
        if (!isAR)
        {
            Camera camera = FindRoot(scene, "Main Camera").GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
        }

        Transform grid = isAR ? FindRoot(scene, "AR Object").Find("Grid") : FindRoot(scene, "Grid");
        foreach (SpriteRenderer cell in grid.GetComponentsInChildren<SpriteRenderer>(true))
            cell.color = isAR ? SlotAR : Slot;
    }

    private static void SetCanvas(Transform ui)
    {
        // Fixed width: layouts are designed for 1080 units across, height varies per device.
        var scaler = ui.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;
    }

    // Title at the top, round buttons along the bottom.
    private static void BuildMenu(Transform ui, MainMenu mainMenu, bool isAR)
    {
        var logo = ui.Find("Logo").GetComponent<TMP_Text>();
        SetRect(logo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, isAR ? -130f : -110f), new Vector2(960f, isAR ? 200f : 300f));
        StyleText(logo, isAR ? 120f : 190f, Text, TextAlignmentOptions.Center);
        logo.lineSpacing = 0f;
        logo.textWrappingMode = TextWrappingModes.NoWrap;

        var menu = (RectTransform)ui.Find("Menu_UI");
        SetRect(menu, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(1000f, 180f));
        var layout = menu.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = 34f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        if (isAR && menu.Find("Settings") == null)
            AddSettingsButton(menu);

        StyleMenuButton(menu.Find("Play"), Green, "icon_play");
        StyleMenuButton(menu.Find("Restart"), Amber, "icon_restart");
        StyleMenuButton(menu.Find("Quit"), Blue, "icon_home");
        StyleMenuButton(menu.Find("Settings"), SlateLight, "icon_settings");
        StyleMenuButton(menu.Find("PlayerStat"), Purple, "icon_stats");

        Transform info = ui.Find("InfoButton");
        if (info != null)
        {
            SetRect((RectTransform)info, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(110f, 110f));
            StyleIconButton(info, Slate, "icon_info", 54f);
            mainMenu.menuOnly = new[] { info.gameObject };
            EditorUtility.SetDirty(mainMenu);
        }
    }

    private static void AddSettingsButton(Transform menu)
    {
        GameObject settings = Object.Instantiate(menu.Find("Quit").gameObject, menu);
        settings.name = "Settings";
        settings.transform.SetSiblingIndex(menu.Find("Quit").GetSiblingIndex());
        foreach (MonoBehaviour behaviour in settings.GetComponents<MonoBehaviour>())
            if (!(behaviour is Button) && !(behaviour is Image))
                Object.DestroyImmediate(behaviour);

        var handler = settings.AddComponent<SettingsButton>();
        SetOnlyListener(settings.GetComponent<Button>(), handler.OnClickSettingsButton);
        settings.SetActive(true);
    }

    private static void StyleMenuButton(Transform button, Color color, string icon)
    {
        if (button == null)
            return;
        ((RectTransform)button).sizeDelta = new Vector2(170f, 170f);
        StyleIconButton(button, color, icon, 84f);
    }

    // Score and best cards, the hold and next frames and the pause button in one top bar.
    private static void BuildHud(Transform ui, InGameUI inGame, bool isAR)
    {
        var root = (RectTransform)ui.Find("InGame_UI");
        RectTransform hud = Child(root, "HUD");
        SetRect(hud, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 250f));
        hud.SetAsFirstSibling();
        inGame.hud = hud;

        Color cardColor = isAR ? CardAR : Card;
        BuildScoreCard(hud, "ScoreCard", 40f, inGame.scoreLabel, inGame.score, cardColor);
        BuildScoreCard(hud, "BestCard", 265f, inGame.highScoreLabel, inGame.highScore, cardColor);

        // AR shows both previews in the world next to the board instead.
        RectTransform next = BuildPreviewCard(hud, "NextCard", -170f, inGame.nextLabel);
        inGame.nextFrame = next.Find("PreviewArea") as RectTransform;
        next.gameObject.SetActive(!isAR);

        RectTransform hold = Child(hud, HoldMarker);
        TMP_Text holdLabel = Get<TMP_Text>(hold.Find("HoldLabel"));
        if (holdLabel == null)
        {
            holdLabel = NewLabel(hold, "HoldLabel", "hud.hold");
            holdLabel.font = inGame.nextLabel.font;
        }
        BuildPreviewCard(hud, HoldMarker, -390f, holdLabel);
        inGame.holdFrame = hold.Find("PreviewArea") as RectTransform;
        Button holdButton = Get<Button>(hold) ?? hold.gameObject.AddComponent<Button>();
        var holdHandler = Get<HoldButton>(hold) ?? hold.gameObject.AddComponent<HoldButton>();
        StyleImage(hold.gameObject, roundedOutline, Outline, CardCorners, true);
        SetOnlyListener(holdButton, holdHandler.OnClickHold);
        hold.gameObject.SetActive(!isAR);

        var pause = (RectTransform)root.Find("Pause");
        if (pause == null)
            pause = (RectTransform)hud.Find("Pause");
        Put(pause, hud, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(110f, 110f));
        StyleIconButton(pause, Slate, "icon_pause", 54f);
        KeepAboveModal(pause, ui);
    }

    // Outlined frame with a caption on top; the shape preview is drawn inside PreviewArea.
    private static RectTransform BuildPreviewCard(RectTransform hud, string name, float x, TMP_Text label)
    {
        RectTransform card = Child(hud, name);
        SetRect(card, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(x, -40f), new Vector2(200f, 170f));
        StyleImage(card.gameObject, roundedOutline, Outline, CardCorners, false);
        Put(label.rectTransform, card, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -14f), new Vector2(-20f, 44f));
        StyleText(label, 30f, Muted, TextAlignmentOptions.Center, upper: true);
        RectTransform preview = Child(card, "PreviewArea");
        preview.anchorMin = Vector2.zero;
        preview.anchorMax = Vector2.one;
        preview.offsetMin = new Vector2(14f, 12f);
        preview.offsetMax = new Vector2(-14f, -58f);
        return card;
    }

    private static void BuildScoreCard(RectTransform hud, string name, float x, TMP_Text label, TMP_Text value, Color color)
    {
        RectTransform card = Child(hud, name);
        SetRect(card, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -40f), new Vector2(205f, 170f));
        StyleImage(card.gameObject, rounded, color, CardCorners, false);

        Put(label.rectTransform, card, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -16f), new Vector2(-24f, 48f));
        StyleText(label, 30f, Muted, TextAlignmentOptions.Center, upper: true);

        Put(value.rectTransform, card, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 14f), new Vector2(-24f, 100f));
        StyleText(value, 70f, Text, TextAlignmentOptions.Center);
    }

    // The top-right button stays clickable above the modal dimmer (it opens Settings on game over).
    private static void KeepAboveModal(RectTransform button, Transform ui)
    {
        Canvas root = ui.GetComponent<Canvas>();
        Canvas canvas = Get<Canvas>(button) ?? button.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = root.sortingOrder + 10;
        if (Get<GraphicRaycaster>(button) == null)
            button.gameObject.AddComponent<GraphicRaycaster>();
    }

    // Popups draw in hierarchy order, so the dimmer placed before them sits right underneath.
    private static void FlattenPopupCanvases(Transform popup)
    {
        foreach (Canvas canvas in popup.GetComponentsInChildren<Canvas>(true))
        {
            GameObject go = canvas.gameObject;
            foreach (GraphicRaycaster raycaster in go.GetComponents<GraphicRaycaster>())
                Object.DestroyImmediate(raycaster);
            foreach (CanvasScaler scaler in go.GetComponents<CanvasScaler>())
                Object.DestroyImmediate(scaler);
            Object.DestroyImmediate(canvas);
        }
    }

    private static GameObject BuildModalBlocker(Transform ui, Transform popup)
    {
        RectTransform blocker = Child(ui, Marker);
        blocker.anchorMin = Vector2.zero;
        blocker.anchorMax = Vector2.one;
        blocker.offsetMin = new Vector2(0f, -200f); // also covers notches and rounding
        blocker.offsetMax = new Vector2(0f, 200f);
        blocker.SetSiblingIndex(popup.GetSiblingIndex());
        var image = StyleImage(blocker.gameObject, null, Dim, 1f, true);
        image.type = Image.Type.Simple;
        blocker.gameObject.SetActive(false);
        return blocker.gameObject;
    }

    // ---------- Popups ----------

    private static void StyleCard(Transform popUp, Vector2 size, bool isAR)
    {
        var rect = (RectTransform)popUp;
        SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        StyleImage(popUp.gameObject, rounded, isAR ? CardAR : Card, CardCorners, true);
    }

    private static TMP_Text StyleTitle(Transform popUp, TMP_Text title, float size = 64f)
    {
        Put(title.rectTransform, popUp, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -50f), new Vector2(-240f, 100f));
        StyleText(title, size, Text, TextAlignmentOptions.Center);
        return title;
    }

    private static void AddCloseButton(Transform popUp)
    {
        RectTransform close = Child(popUp, "Close");
        SetRect(close, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(96f, 96f));
        StyleImage(close.gameObject, rounded, Subtle, ButtonCorners, true);
        RectTransform icon = Child(close, "Image");
        SetRect(icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(42f, 42f));
        StyleImage(icon.gameObject, LoadSprite("icon_close"), Muted, 1f, false);

        Button button = Get<Button>(close) ?? close.gameObject.AddComponent<Button>();
        var handler = Get<ClosePopupButton>(close) ?? close.gameObject.AddComponent<ClosePopupButton>();
        handler.popUp = popUp.gameObject;
        SetOnlyListener(button, handler.OnClickClose);
        close.SetAsLastSibling();
    }

    private static void StyleSettings(Transform settings, SettingsMenu menu, bool isAR)
    {
        StyleCard(settings, new Vector2(900f, 640f), isAR);

        TMP_Text title = Get<TMP_Text>(settings.Find("Title")) ?? NewLabel(settings, "Title", "settings.title");
        StyleTitle(settings, title);

        Transform sound = settings.Find("Sound");
        Transform vibration = settings.Find("Vibration");
        if (vibration == null)
            vibration = CloneTile(sound, "Vibration");
        StyleTile(sound, new Vector2(-260f, 0f), Blue);
        Transform onIcon = sound.Find("Image");
        Transform offIcon = sound.Find("Image (1)");
        StyleIcon(onIcon, "icon_sound", 120f);
        StyleIcon(offIcon, "icon_sound_off", 120f);
        menu.soundCross = offIcon.gameObject;
        menu.soundOnIcon = onIcon.gameObject;
        EditorUtility.SetDirty(menu);

        StyleTile(vibration, new Vector2(0f, 0f), Cyan);
        Transform vibrationOn = vibration.Find("Image");
        Transform vibrationOff = vibration.Find("Image (1)");
        StyleIcon(vibrationOn, "icon_vibrate", 120f);
        StyleIcon(vibrationOff, "icon_vibrate_off", 120f);
        vibrationOff.gameObject.SetActive(false);
        vibrationOn.gameObject.SetActive(true);
        menu.vibrationOnIcon = vibrationOn.gameObject;
        menu.vibrationOffIcon = vibrationOff.gameObject;
        menu.vibrationLabel = Get<LocalizedText>(vibration.Find("Caption"));
        SetOnlyListener(vibration.GetComponent<Button>(), menu.ToggleVibration);

        Transform language = settings.Find("Language");
        StyleTile(language, new Vector2(260f, 0f), Purple);
        StyleLanguageTile(language);

        AddCloseButton(settings);
    }

    // Copy of the sound tile (button, two icons, caption) for another on/off setting.
    private static Transform CloneTile(Transform source, string name)
    {
        GameObject copy = Object.Instantiate(source.gameObject, source.parent);
        copy.name = name;
        copy.transform.SetSiblingIndex(source.GetSiblingIndex() + 1);

        LocalizedText caption = Get<LocalizedText>(copy.transform.Find("Caption"));
        if (caption != null)
        {
            var so = new SerializedObject(caption);
            so.FindProperty("key").stringValue = "settings.vibration.on";
            so.ApplyModifiedPropertiesWithoutUndo();
            caption.GetComponent<TMP_Text>().text = Localization.Get("settings.vibration.on");
        }
        return copy.transform;
    }

    private static void StyleTile(Transform tile, Vector2 position, Color color)
    {
        SetRect((RectTransform)tile, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(220f, 220f));
        StyleImage(tile.gameObject, rounded, color, ButtonCorners * 0.9f, true);

        var caption = Get<TMP_Text>(tile.Find("Caption"));
        if (caption != null)
        {
            SetRect(caption.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -185f), new Vector2(250f, 120f));
            StyleText(caption, 34f, Muted, TextAlignmentOptions.Center);
        }
    }

    private static void StyleStats(Transform stats, bool isAR)
    {
        StyleCard(stats, new Vector2(900f, 640f), isAR);
        StyleTitle(stats, stats.Find("Title").GetComponent<TMP_Text>());

        var labels = (RectTransform)stats.Find("1stColumn");
        var values = (RectTransform)stats.Find("2ndColumn");
        SetRect(labels, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-160f, 0f), new Vector2(460f, 400f));
        SetRect(values, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(230f, 0f), new Vector2(300f, 400f));
        foreach (TMP_Text label in labels.GetComponentsInChildren<TMP_Text>(true))
            StyleText(label, 42f, Muted, TextAlignmentOptions.MidlineLeft);
        foreach (TMP_Text value in values.GetComponentsInChildren<TMP_Text>(true))
            StyleText(value, 50f, Text, TextAlignmentOptions.MidlineRight);

        Transform trash = stats.Find("Trash");
        if (trash != null)
        {
            SetRect((RectTransform)trash, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(100f, 100f));
            StyleIconButton(trash, Red, "icon_trash", 52f);
        }

        AddCloseButton(stats);
    }

    private static void StyleGameOver(Transform gameOver, bool isAR)
    {
        StyleCard(gameOver, new Vector2(900f, 780f), isAR);
        StyleTitle(gameOver, gameOver.Find("GameOverText").GetComponent<TMP_Text>(), 84f);

        TMP_Text caption = Get<TMP_Text>(gameOver.Find("ScoreCaption")) ??
                           NewLabel(gameOver, "ScoreCaption", "gameover.score");
        SetRect(caption.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(700f, 60f));
        StyleText(caption, 36f, Muted, TextAlignmentOptions.Center, upper: true);

        Transform score = gameOver.Find("Score");
        score.gameObject.SetActive(true);
        var scoreText = score.GetComponent<TMP_Text>();
        SetRect(scoreText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(700f, 170f));
        StyleText(scoreText, 150f, Accent, TextAlignmentOptions.Center);

        Transform home = gameOver.Find("HomeButton");
        home.gameObject.SetActive(true);
        Transform restart = gameOver.Find("RestartButton");
        if (restart == null)
            restart = CreateRestartButton(gameOver, home);

        SetRect((RectTransform)restart, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-130f, -220f), new Vector2(200f, 200f));
        SetRect((RectTransform)home, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(130f, -220f), new Vector2(200f, 200f));
        StyleIconButton(restart, Amber, "icon_restart", 96f);
        StyleIconButton(home, Blue, "icon_home", 96f);

        // The card switches title and caption for a finished sprint.
        var popUp = gameOver.GetComponentInChildren<GameOverPopUp>(true);
        if (popUp != null)
        {
            popUp.title = Get<LocalizedText>(gameOver.Find("GameOverText"));
            popUp.caption = Get<LocalizedText>(caption.transform);
            EditorUtility.SetDirty(popUp);
        }
    }

    private static Transform CreateRestartButton(Transform gameOver, Transform home)
    {
        GameObject restart = Object.Instantiate(home.gameObject, gameOver);
        restart.name = "RestartButton";
        foreach (MonoBehaviour behaviour in restart.GetComponents<MonoBehaviour>())
            if (!(behaviour is Button) && !(behaviour is Image))
                Object.DestroyImmediate(behaviour);

        var handler = restart.AddComponent<RestartButton>();
        SetOnlyListener(restart.GetComponent<Button>(), handler.OnClickRestartButton);
        return restart.transform;
    }

    private static void StyleModeSelect(Transform modes)
    {
        StyleCard(modes, new Vector2(900f, 1020f), false);
        StyleTitle(modes, modes.Find("Title").GetComponent<TMP_Text>());

        Transform easy = modes.Find("EasyButton");
        Transform sprint = modes.Find(SprintMarker) ?? CloneModeButton(easy, SprintMarker, "mode.sprint", h => h.OnClickSprintButton);
        Transform zen = modes.Find("ZenButton") ?? CloneModeButton(easy, "ZenButton", "mode.puzzle", h => h.OnClickPuzzleButton);

        StyleModeGrid(easy, modes.Find("HardButton"), sprint, zen, 200f);
        StyleModeTile(modes.Find("ARButton"), new Vector2(0f, -375f), true, Cyan, "mode_ar", "mode.ar");
        AddCloseButton(modes);
    }

    // AR has no lobby popup: after placing the board, Play opens this card to pick a mode.
    private static void BuildARModeSelect(Scene scene, Transform popup)
    {
        var target = FindInScene<ContinueButton>(scene);
        RectTransform card = Child(popup, "Difficulty");
        card.SetSiblingIndex(popup.Find("ARinfo").GetSiblingIndex());
        StyleCard(card, new Vector2(900f, 850f), true);
        TMP_Text title = Get<TMP_Text>(card.Find("Title")) ?? NewLabel(card, "Title", "mode.title");
        StyleTitle(card, title);

        StyleModeGrid(
            ARModeButton(card, "EasyButton", "mode.easy", target.OnClickContinueButton),
            ARModeButton(card, "HardButton", "mode.hard", target.OnClickContinueHardButton),
            ARModeButton(card, SprintMarker, "mode.sprint", target.OnClickSprintButton),
            ARModeButton(card, "ZenButton", "mode.puzzle", target.OnClickPuzzleButton),
            115f);
        AddCloseButton(card);
        card.gameObject.SetActive(false);

        var popUps = FindInScene<PopUp>(scene);
        popUps.difficultyPopUp = card.gameObject;
        EditorUtility.SetDirty(popUps);
    }

    private static Transform ARModeButton(RectTransform card, string name, string key, UnityAction onClick)
    {
        RectTransform button = Child(card, name);
        Button click = Get<Button>(button) ?? button.gameObject.AddComponent<Button>();
        if (button.Find("Name") == null)
            NewLabel(button, "Name", key);
        if (button.Find("Description") == null)
            NewLabel(button, "Description", key + ".desc");
        StyleImage(button.gameObject, rounded, Slate, ButtonCorners, true);
        click.targetGraphic = Get<Image>(button);
        SetOnlyListener(click, onClick);
        return button;
    }

    // Easy, Hard, Sprint and Zen as a 2x2 grid of icon tiles; topY is the centre of the first row.
    private static void StyleModeGrid(Transform easy, Transform hard, Transform sprint, Transform zen, float topY)
    {
        const float Column = 200f, Row = 320f;
        StyleModeTile(easy, new Vector2(-Column, topY), false, Green, "mode_easy", "mode.easy");
        StyleModeTile(hard, new Vector2(Column, topY), false, Amber, "mode_hard", "mode.hard");
        StyleModeTile(sprint, new Vector2(-Column, topY - Row), false, Purple, "mode_sprint", "mode.sprint");
        StyleModeTile(zen, new Vector2(Column, topY - Row), false, Blue, "mode_puzzle", "mode.puzzle");
    }

    // Icon in a soft circle, the mode name and one short line. Square tile, or a wide row (AR).
    private static void StyleModeTile(Transform button, Vector2 position, bool wide, Color color, string icon, string key)
    {
        if (button == null)
            return;
        var rect = (RectTransform)button;
        SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, wide ? new Vector2(780f, 170f) : new Vector2(380f, 300f));
        StyleImage(button.gameObject, rounded, color, ButtonCorners, true);

        RectTransform badge = Child(button, ModeIconMarker);
        badge.SetAsFirstSibling();
        if (wide)
            SetRect(badge, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(110f, 110f));
        else
            SetRect(badge, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(116f, 116f));
        StyleImage(badge.gameObject, rounded, new Color(1f, 1f, 1f, 0.2f), 3f, false);
        RectTransform glyph = Child(badge, "Glyph");
        StyleIcon(glyph, "icon_" + icon, wide ? 64f : 68f);

        TMP_Text[] texts = button.GetComponentsInChildren<TMP_Text>(true);
        if (texts.Length < 2)
            return;
        SetKey(texts[0], key);
        SetKey(texts[1], key + ".desc");

        RectTransform name = texts[0].rectTransform, description = texts[1].rectTransform;
        if (wide)
        {
            SetRect(name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            name.offsetMin = new Vector2(176f, 80f);
            name.offsetMax = new Vector2(-30f, -18f);
            SetRect(description, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            description.offsetMin = new Vector2(176f, 22f);
            description.offsetMax = new Vector2(-30f, -96f);
            StyleText(texts[0], 54f, Text, TextAlignmentOptions.MidlineLeft);
            StyleText(texts[1], 32f, new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.MidlineLeft);
        }
        else
        {
            SetRect(name, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(-30f, 64f));
            SetRect(description, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -224f), new Vector2(-36f, 50f));
            StyleText(texts[0], 52f, Text, TextAlignmentOptions.Center);
            StyleText(texts[1], 30f, new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.Center);
        }
        texts[0].fontStyle = FontStyles.Bold;
    }

    private static void SetKey(TMP_Text text, string key)
    {
        LocalizedText localized = Get<LocalizedText>(text.transform) ?? text.gameObject.AddComponent<LocalizedText>();
        var so = new SerializedObject(localized);
        so.FindProperty("key").stringValue = key;
        so.ApplyModifiedPropertiesWithoutUndo();
        text.text = Localization.Get(key);
    }

    // "Leave this game?" card: Stay closes it, Leave quits like the Home button would.
    private static void BuildQuitConfirm(Scene scene, Transform popup, bool isAR)
    {
        var quit = FindInScene<QuitGameButton>(scene);
        RectTransform card = Child(popup, QuitConfirmMarker);
        StyleCard(card, new Vector2(900f, 640f), isAR);

        TMP_Text title = Get<TMP_Text>(card.Find("Title")) ?? NewLabel(card, "Title", "quit.title");
        StyleTitle(card, title);
        TMP_Text message = Get<TMP_Text>(card.Find("Message")) ?? NewLabel(card, "Message", "quit.message");
        SetRect(message.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(760f, 160f));
        StyleText(message, 42f, Muted, TextAlignmentOptions.Center);

        RectTransform stay = ConfirmButton(card, "StayButton", "quit.stay", new Vector2(-195f, -175f), Slate);
        var close = Get<ClosePopupButton>(stay) ?? stay.gameObject.AddComponent<ClosePopupButton>();
        close.popUp = card.gameObject;
        SetOnlyListener(stay.GetComponent<Button>(), close.OnClickClose);

        RectTransform leave = ConfirmButton(card, "LeaveButton", "quit.leave", new Vector2(195f, -175f), Red);
        SetOnlyListener(leave.GetComponent<Button>(), quit.OnClickConfirmQuit);

        AddCloseButton(card);
        card.gameObject.SetActive(false);

        var popUps = FindInScene<PopUp>(scene);
        popUps.quitConfirmPopUp = card.gameObject;
        EditorUtility.SetDirty(popUps);
    }

    private static RectTransform ConfirmButton(RectTransform card, string name, string key, Vector2 position, Color color)
    {
        RectTransform button = Child(card, name);
        Button click = Get<Button>(button) ?? button.gameObject.AddComponent<Button>();
        SetRect(button, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(360f, 150f));
        click.targetGraphic = StyleImage(button.gameObject, rounded, color, ButtonCorners, true);

        TMP_Text label = Get<TMP_Text>(button.Find("Label")) ?? NewLabel(button, "Label", key);
        SetRect(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        StyleText(label, 50f, Text, TextAlignmentOptions.Center);
        label.fontStyle = FontStyles.Bold;
        return button;
    }

    // Globe icon above the language code, like the icons on the other setting tiles.
    private static void StyleLanguageTile(Transform language)
    {
        if (language == null)
            return;
        RectTransform globe = Child(language, "Globe");
        globe.SetAsFirstSibling();
        StyleIcon(globe, "icon_language", 92f);
        globe.anchoredPosition = new Vector2(0f, 30f);

        var code = language.Find("Code").GetComponent<TMP_Text>();
        SetRect(code.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -56f), new Vector2(180f, 60f));
        StyleText(code, 46f, Text, TextAlignmentOptions.Center);
        code.fontStyle = FontStyles.Bold;
    }

    // Copy of the easy mode button with its own texts and click handler.
    private static Transform CloneModeButton(Transform source, string name, string key,
                                             System.Func<ContinueButton, UnityAction> handler)
    {
        var target = source.GetComponent<Button>().onClick.GetPersistentTarget(0) as ContinueButton;
        if (target == null)
            throw new System.Exception("[UI Redesign] Easy button has no ContinueButton listener");

        GameObject copy = Object.Instantiate(source.gameObject, source.parent);
        copy.name = name;
        copy.transform.SetSiblingIndex(source.parent.Find("ARButton").GetSiblingIndex());
        SetOnlyListener(copy.GetComponent<Button>(), handler(target));

        foreach (LocalizedText text in copy.GetComponentsInChildren<LocalizedText>(true))
        {
            var so = new SerializedObject(text);
            SerializedProperty property = so.FindProperty("key");
            string newKey = property.stringValue.Replace("mode.easy", key);
            property.stringValue = newKey;
            so.ApplyModifiedPropertiesWithoutUndo();
            text.GetComponent<TMP_Text>().text = Localization.Get(newKey);
        }
        return copy.transform;
    }

    private static void StyleARInfo(Transform info)
    {
        StyleCard(info, new Vector2(900f, 860f), true);
        StyleTitle(info, info.Find("Title").GetComponent<TMP_Text>());

        var rows = (RectTransform)info.Find("1stColumn");
        SetRect(rows, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(780f, 560f));
        foreach (TMP_Text row in rows.GetComponentsInChildren<TMP_Text>(true))
            StyleText(row, 40f, Text, TextAlignmentOptions.MidlineLeft);

        AddCloseButton(info);
    }

    // ---------- AR scanning UI ----------

    private static void BuildScanFeedback(Scene scene, Transform ui, Material planeMaterial)
    {
        RectTransform root = Child(ui, "ScanFeedback");
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        root.SetSiblingIndex(ui.Find(Marker).GetSiblingIndex());

        RectTransform hint = Child(root, "ScanHint");
        SetRect(hint, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -360f), new Vector2(920f, 130f));
        StyleImage(hint.gameObject, rounded, Hex(0x0B1220, 0.75f), ButtonCorners, false);
        TMP_Text hintLabel = LabelIn(hint, "Label", "ar.scan", 42f, Text);

        RectTransform toast = Child(root, "Toast");
        SetRect(toast, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(760f, 140f));
        Image toastImage = StyleImage(toast.gameObject, rounded, Hex(0x22C55E, 0.95f), ButtonCorners, false);
        TMP_Text toastLabel = LabelIn(toast, "Label", "ar.found", 54f, Text);
        toast.gameObject.SetActive(false);

        var feedback = Get<ARScanFeedback>(root) ?? root.gameObject.AddComponent<ARScanFeedback>();
        var controller = FindInScene<ARController>(scene);
        feedback.planeManager = controller.ARPlaneManager;
        feedback.hintPanel = hint.gameObject;
        feedback.hintLabel = hintLabel;
        feedback.toast = toast;
        feedback.toastLabel = toastLabel;
        feedback.toastBackground = toastImage;
        feedback.planeMaterial = planeMaterial;
        controller.feedback = feedback;
        EditorUtility.SetDirty(feedback);
        EditorUtility.SetDirty(controller);
    }

    // Text set by ARScanFeedback, so no LocalizedText (it would overwrite the text when shown).
    private static TMP_Text LabelIn(RectTransform parent, string name, string key, float size, Color color)
    {
        TMP_Text label = Get<TMP_Text>(parent.Find(name)) ?? NewLabel(parent, name, key);
        LocalizedText localized = Get<LocalizedText>(label.transform);
        if (localized != null)
            Object.DestroyImmediate(localized);
        RectTransform rect = label.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(30f, 10f);
        rect.offsetMax = new Vector2(-30f, -10f);
        StyleText(label, size, color, TextAlignmentOptions.Center);
        return label;
    }

    // ---------- Gameplay feedback ----------

    // Full-screen layer for the floating points and the announcer, plus a world-space burst.
    private static void BuildFeedback(Scene scene, Transform ui)
    {
        RectTransform root = Child(ui, FeedbackMarker);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.pivot = new Vector2(0.5f, 0.5f);
        root.offsetMin = root.offsetMax = Vector2.zero;
        root.SetSiblingIndex(ui.Find(Marker).GetSiblingIndex()); // below popups and the dimmer

        TMP_FontAsset font = FindInScene<InGameUI>(scene).score.font;

        TMP_Text points = FeedbackLabel(root, "ScorePopup", font, 84f, Text, new Vector2(600f, 140f), Vector2.zero);
        points.text = "+800";
        points.outlineWidth = 0.18f;
        points.outlineColor = new Color32(2, 6, 23, 255);

        TMP_Text announcer = FeedbackLabel(root, "Announcer", font, 110f, Text, new Vector2(1000f, 420f), new Vector2(0f, 200f));
        announcer.text = "Combo x2";
        announcer.outlineWidth = 0.2f;
        announcer.outlineColor = new Color32(2, 6, 23, 255);
        announcer.lineSpacing = -10f;

        var feedback = Get<GameFeedback>(root) ?? root.gameObject.AddComponent<GameFeedback>();
        feedback.scorePopup = points;
        feedback.announcer = announcer;
        feedback.lineBurst = BuildLineBurst(scene);
        EditorUtility.SetDirty(feedback);
    }

    private static TMP_Text FeedbackLabel(RectTransform parent, string name, TMP_FontAsset font, float size, Color color,
                                          Vector2 rectSize, Vector2 position)
    {
        RectTransform rect = Child(parent, name);
        TMP_Text label = Get<TMP_Text>(rect) ?? rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null)
            label.font = font;
        SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, rectSize);
        StyleText(label, size, color, TextAlignmentOptions.Center);
        label.fontStyle = FontStyles.Bold;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        rect.gameObject.SetActive(false);
        return label;
    }

    // Sparks thrown up and out along a cleared row; emitted from code, one row at a time.
    private static ParticleSystem BuildLineBurst(Scene scene)
    {
        ParticleSystem burst = null;
        foreach (GameObject rootObject in scene.GetRootGameObjects())
            if (rootObject.name == "LineBurst" && rootObject.TryGetComponent(out burst))
                break;

        if (burst == null)
        {
            var go = new GameObject("LineBurst");
            SceneManager.MoveGameObjectToScene(go, scene);
            burst = go.AddComponent<ParticleSystem>();
        }
        burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = burst.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, Accent);
        main.gravityModifier = 1.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 600;

        ParticleSystem.EmissionModule emission = burst.emission;
        emission.rateOverTime = 0f;

        ParticleSystem.ShapeModule shape = burst.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(10f, 0.6f, 0.3f);
        shape.randomDirectionAmount = 0.6f;

        ParticleSystem.ColorOverLifetimeModule fade = burst.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        ParticleSystem.SizeOverLifetimeModule shrink = burst.sizeOverLifetime;
        shrink.enabled = true;
        shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        var renderer = burst.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
        renderer.sortingOrder = 50;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        EditorUtility.SetDirty(burst);
        return burst;
    }

    // ---------- Helpers ----------

    private static void StyleIconButton(Transform button, Color color, string icon, float iconSize)
    {
        StyleImage(button.gameObject, rounded, color, ButtonCorners, true);
        StyleIcon(button.Find("Image"), icon, iconSize);
    }

    private static void StyleIcon(Transform icon, string sprite, float size)
    {
        if (icon == null)
            return;
        var rect = (RectTransform)icon;
        SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
        Image image = StyleImage(icon.gameObject, LoadSprite(sprite), Color.white, 1f, false);
        image.preserveAspect = true;
    }

    private static Image StyleImage(GameObject go, Sprite sprite, Color color, float cornerScale, bool raycast)
    {
        Image image = Get<Image>(go.transform) ?? go.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = raycast || Get<Button>(go.transform) != null;
        image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.pixelsPerUnitMultiplier = cornerScale;

        // Neutral tints so the image colour shows as designed; pressing darkens slightly.
        if (go.TryGetComponent(out Button button))
        {
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.4f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
        }
        return image;
    }

    private static void StyleText(TMP_Text text, float size, Color color, TextAlignmentOptions alignment, bool upper = false)
    {
        text.enableAutoSizing = true;
        text.fontSizeMax = size;
        text.fontSizeMin = Mathf.Round(size * 0.45f);
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.fontStyle = upper ? FontStyles.UpperCase : FontStyles.Normal;
        EditorUtility.SetDirty(text);
    }

    private static TMP_Text NewLabel(Transform parent, string name, string key)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LocalizedText));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);

        var label = go.GetComponent<TextMeshProUGUI>();
        label.text = Localization.Get(key);
        label.textWrappingMode = TextWrappingModes.Normal;

        var localized = new SerializedObject(go.GetComponent<LocalizedText>());
        localized.FindProperty("key").stringValue = key;
        localized.ApplyModifiedPropertiesWithoutUndo();
        return label;
    }

    // GetComponent returns a fake null in the editor, which breaks the ?? operator.
    private static T Get<T>(Transform t) where T : Component
    {
        return t != null && t.TryGetComponent(out T component) ? component : null;
    }

    private static RectTransform Child(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
            return (RectTransform)existing;

        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Put(RectTransform rect, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                            Vector2 position, Vector2 size)
    {
        rect.SetParent(parent, false);
        SetRect(rect, anchorMin, anchorMax, pivot, position, size);
    }

    private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        SetRect(rect, anchor, anchor, pivot, position, size);
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                                Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
    }

    private static void SetOnlyListener(Button button, UnityAction action)
    {
        while (button.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(button.onClick, 0);
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null)
                return found;
        }
        throw new System.Exception($"[UI Redesign] {typeof(T).Name} not found in {scene.name}");
    }

    private static Transform FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == name)
                return root.transform;
        throw new System.Exception($"[UI Redesign] '{name}' not found in scene {scene.name}");
    }

    private static Color Hex(int rgb, float alpha = 1f)
    {
        return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
    }
}
