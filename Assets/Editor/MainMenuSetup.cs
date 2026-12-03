using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MainMenuSetup
{
    private const string UiSpriteDir = "Assets/Sprites/UI";
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string GameplayScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Tools/Setup Main Menu Scene")]
    public static void SetupMainMenuScene()
    {
        Debug.Log("[MainMenuSetup] Starting Main Menu setup...");

        // 1. Configure Sprite import settings cleanly (Single, Point filter)
        Sprite bgSprite = EnsureUiSprite($"{UiSpriteDir}/bg_mainmenu.png", 4096);
        Sprite bannerSprite = EnsureUiSprite($"{UiSpriteDir}/banner_title.png", 2048);
        Sprite btnNormalSprite = EnsureUiSprite($"{UiSpriteDir}/btn_wood_normal.png", 2048);
        Sprite btnPressedSprite = EnsureUiSprite($"{UiSpriteDir}/btn_wood_pressed.png", 2048);
        Sprite swordSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSpriteDir}/Sword.png");

        if (bgSprite == null || bannerSprite == null || btnNormalSprite == null || btnPressedSprite == null)
        {
            Debug.LogError("[MainMenuSetup] Missing one or more required UI sprites in Assets/Sprites/UI/!");
            return;
        }

        TMP_FontAsset pixelFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{UiSpriteDir}/Gixel SDF.asset");
        TMP_FontAsset vietnameseFont = ResolveVietnameseFont();

        // 2. Create clean MainMenu scene
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Camera
        GameObject camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        Camera cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.14f, 0.10f, 1f);
        camGO.AddComponent<AudioListener>();

        // EventSystem (New Input System)
        GameObject esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();
        esGO.AddComponent<InputSystemUIInputModule>();

        // Canvas
        GameObject canvasGO = new GameObject("MainMenuCanvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();
        MainMenuController controller = canvasGO.AddComponent<MainMenuController>();

        // Background
        GameObject bgGO = CreateUiObject("Background", canvasGO.transform);
        StretchFull(bgGO.GetComponent<RectTransform>());
        Image bgImg = bgGO.AddComponent<Image>();
        bgImg.sprite = bgSprite;
        bgImg.preserveAspect = false;
        bgImg.raycastTarget = false;

        // Title Banner
        GameObject bannerGO = CreateUiObject("TitleBanner", canvasGO.transform);
        RectTransform bannerRT = bannerGO.GetComponent<RectTransform>();
        bannerRT.anchorMin = new Vector2(0.5f, 0.5f);
        bannerRT.anchorMax = new Vector2(0.5f, 0.5f);
        bannerRT.sizeDelta = new Vector2(560f, 330f);
        bannerRT.anchoredPosition = new Vector2(0f, 145f);
        Image bannerImg = bannerGO.AddComponent<Image>();
        bannerImg.sprite = bannerSprite;
        bannerImg.preserveAspect = true;
        bannerImg.raycastTarget = false;

        // Title Text ("FOREST\nQUEST")
        GameObject titleTextGO = CreateUiObject("TitleText", bannerGO.transform);
        RectTransform titleRT = titleTextGO.GetComponent<RectTransform>();
        StretchFull(titleRT, new Vector2(45f, 40f), new Vector2(-45f, -40f));
        TextMeshProUGUI titleTMP = titleTextGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text = "FOREST\nQUEST";
        titleTMP.fontSize = 72;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.color = new Color(1f, 0.85f, 0.15f, 1f);
        titleTMP.lineSpacing = -10f;
        titleTMP.enableVertexGradient = true;
        titleTMP.colorGradient = new VertexGradient(
            new Color(1f, 0.96f, 0.35f, 1f),
            new Color(1f, 0.96f, 0.35f, 1f),
            new Color(1f, 0.62f, 0.05f, 1f),
            new Color(1f, 0.62f, 0.05f, 1f)
        );
        titleTMP.outlineWidth = 0.25f;
        titleTMP.outlineColor = new Color32(36, 18, 8, 255);
        titleTMP.raycastTarget = false;
        if (pixelFont != null) titleTMP.font = pixelFont;

        // Buttons Container (2 buttons: CHƠI & HƯỚNG DẪN, no Options, no Quit)
        GameObject btnContainer = CreateUiObject("ButtonsContainer", canvasGO.transform);
        RectTransform containerRT = btnContainer.GetComponent<RectTransform>();
        containerRT.anchorMin = new Vector2(0.5f, 0.5f);
        containerRT.anchorMax = new Vector2(0.5f, 0.5f);
        containerRT.sizeDelta = new Vector2(360f, 220f);
        containerRT.anchoredPosition = new Vector2(0f, -135f);

        VerticalLayoutGroup vlg = btnContainer.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 22f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        Button playBtn = CreateWoodButton("PlayButton", btnContainer.transform, "CHƠI",
            new Vector2(330f, 92f), 34, btnNormalSprite, btnPressedSprite, swordSprite, true, vietnameseFont);

        Button guideBtn = CreateWoodButton("GuideButton", btnContainer.transform, "HƯỚNG DẪN",
            new Vector2(330f, 92f), 32, btnNormalSprite, btnPressedSprite, swordSprite, false, vietnameseFont);

        // GuidePanel (centered modal, hidden by default)
        GameObject guidePanel = CreateGuidePanel(canvasGO.transform, bannerSprite, btnNormalSprite, btnPressedSprite, vietnameseFont, out Button closeBtn);
        guidePanel.SetActive(false);

        // Wire MainMenuController
        SerializedObject ctrlSO = new SerializedObject(controller);
        ctrlSO.FindProperty("gameplaySceneName").stringValue = "SampleScene";
        ctrlSO.FindProperty("playButton").objectReferenceValue = playBtn;
        ctrlSO.FindProperty("guideButton").objectReferenceValue = guideBtn;
        ctrlSO.FindProperty("guidePanel").objectReferenceValue = guidePanel;
        ctrlSO.FindProperty("closeGuideButton").objectReferenceValue = closeBtn;
        ctrlSO.ApplyModifiedProperties();

        // 3. Save MainMenu.unity
        string sceneDir = Path.GetDirectoryName(MainMenuScenePath);
        if (!string.IsNullOrEmpty(sceneDir) && !Directory.Exists(sceneDir))
        {
            Directory.CreateDirectory(sceneDir);
        }
        EditorSceneManager.SaveScene(scene, MainMenuScenePath);

        // 4. Register MainMenu (0) and SampleScene (1) in Build Settings
        UpdateBuildSettings();

        AssetDatabase.SaveAssets();
        Debug.Log("[MainMenuSetup] Main Menu setup completed successfully!");
    }

    private static GameObject CreateGuidePanel(
        Transform parent,
        Sprite woodFrameSprite,
        Sprite btnNormal,
        Sprite btnPressed,
        TMP_FontAsset font,
        out Button closeButton)
    {
        GameObject panel = CreateUiObject("GuidePanel", parent);
        StretchFull(panel.GetComponent<RectTransform>());

        // Dim overlay to focus attention & block background clicks
        Image dimImg = panel.AddComponent<Image>();
        dimImg.color = new Color(0f, 0f, 0f, 0.72f);
        dimImg.raycastTarget = true;

        // Centered Wood Frame
        GameObject frameGO = CreateUiObject("WoodFrame", panel.transform);
        RectTransform frameRT = frameGO.GetComponent<RectTransform>();
        frameRT.anchorMin = new Vector2(0.5f, 0.5f);
        frameRT.anchorMax = new Vector2(0.5f, 0.5f);
        frameRT.sizeDelta = new Vector2(820f, 540f);
        frameRT.anchoredPosition = Vector2.zero;

        Image frameImg = frameGO.AddComponent<Image>();
        frameImg.sprite = woodFrameSprite;
        frameImg.preserveAspect = false;

        // Header
        GameObject headerGO = CreateUiObject("HeaderText", frameGO.transform);
        RectTransform headerRT = headerGO.GetComponent<RectTransform>();
        headerRT.anchorMin = new Vector2(0.5f, 1f);
        headerRT.anchorMax = new Vector2(0.5f, 1f);
        headerRT.sizeDelta = new Vector2(600f, 52f);
        headerRT.anchoredPosition = new Vector2(0f, -86f);

        TextMeshProUGUI headerTMP = headerGO.AddComponent<TextMeshProUGUI>();
        headerTMP.text = "HƯỚNG DẪN CHƠI";
        headerTMP.fontSize = 32;
        headerTMP.fontStyle = FontStyles.Bold;
        headerTMP.alignment = TextAlignmentOptions.Center;
        headerTMP.color = new Color(1f, 0.85f, 0.20f, 1f);
        headerTMP.outlineWidth = 0.22f;
        headerTMP.outlineColor = new Color32(30, 15, 5, 255);
        if (font != null) headerTMP.font = font;

        // Body Content (Controls + Quest)
        GameObject contentGO = CreateUiObject("GuideContentText", frameGO.transform);
        RectTransform contentRT = contentGO.GetComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0.5f, 0.5f);
        contentRT.anchorMax = new Vector2(0.5f, 0.5f);
        contentRT.sizeDelta = new Vector2(600f, 250f);
        contentRT.anchoredPosition = new Vector2(0f, -8f);

        TextMeshProUGUI contentTMP = contentGO.AddComponent<TextMeshProUGUI>();
        contentTMP.text =
            "<color=#FFD95A><b>ĐIỀU KHIỂN:</b></color>\n" +
            "  •  <b>Di chuyển:</b> WASD / Phím mũi tên\n" +
            "  •  <b>Tấn công:</b> Chuột trái\n" +
            "  •  <b>Đổi vũ khí:</b> Phím 1 - 2 - 3\n" +
            "  •  <b>Lướt (Dash):</b> Space\n\n" +
            "<color=#FFD95A><b>NHIỆM VỤ:</b></color>\n" +
            "  Tiêu diệt toàn bộ quái vật (slime, ghost, grape) trong khu rừng để chiến thắng!";
        contentTMP.fontSize = 22;
        contentTMP.alignment = TextAlignmentOptions.TopLeft;
        contentTMP.color = new Color(0.98f, 0.95f, 0.86f, 1f);
        contentTMP.lineSpacing = 8f;
        contentTMP.outlineWidth = 0.16f;
        contentTMP.outlineColor = new Color32(25, 12, 4, 255);
        if (font != null) contentTMP.font = font;

        // Close Button
        closeButton = CreateWoodButton("CloseButton", frameGO.transform, "ĐÓNG",
            new Vector2(230f, 70f), 28, btnNormal, btnPressed, null, false, font);
        RectTransform closeRT = closeButton.GetComponent<RectTransform>();
        closeRT.anchorMin = new Vector2(0.5f, 0f);
        closeRT.anchorMax = new Vector2(0.5f, 0f);
        closeRT.anchoredPosition = new Vector2(0f, 76f);

        return panel;
    }

    private static Button CreateWoodButton(
        string name,
        Transform parent,
        string labelText,
        Vector2 size,
        float fontSize,
        Sprite normalSprite,
        Sprite pressedSprite,
        Sprite swordSprite,
        bool showSwordByDefault,
        TMP_FontAsset font)
    {
        GameObject btnGO = CreateUiObject(name, parent);
        RectTransform rt = btnGO.GetComponent<RectTransform>();
        rt.sizeDelta = size;

        Image img = btnGO.AddComponent<Image>();
        img.sprite = normalSprite;
        img.preserveAspect = false;

        Button btn = btnGO.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.SpriteSwap;
        btn.spriteState = new SpriteState
        {
            highlightedSprite = normalSprite,
            pressedSprite = pressedSprite,
            selectedSprite = normalSprite,
            disabledSprite = normalSprite
        };

        // Label
        GameObject labelGO = CreateUiObject("Label", btnGO.transform);
        StretchFull(labelGO.GetComponent<RectTransform>(), new Vector2(12f, 6f), new Vector2(-12f, -6f));
        TextMeshProUGUI tmp = labelGO.AddComponent<TextMeshProUGUI>();
        tmp.text = labelText;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = new Color32(36, 18, 8, 255);
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;

        // Decorative Sword Hover Icon
        if (swordSprite != null)
        {
            GameObject swordGO = CreateUiObject("SwordIcon", btnGO.transform);
            RectTransform swordRT = swordGO.GetComponent<RectTransform>();
            swordRT.anchorMin = new Vector2(0f, 0.5f);
            swordRT.anchorMax = new Vector2(0f, 0.5f);
            swordRT.sizeDelta = new Vector2(48f, 48f);
            swordRT.anchoredPosition = new Vector2(-22f, 0f);
            swordRT.localRotation = Quaternion.Euler(0f, 0f, -45f);

            Image swordImg = swordGO.AddComponent<Image>();
            swordImg.sprite = swordSprite;
            swordImg.preserveAspect = true;
            swordImg.raycastTarget = false;

            MenuButtonHover hover = btnGO.AddComponent<MenuButtonHover>();
            SerializedObject hoverSO = new SerializedObject(hover);
            hoverSO.FindProperty("hoverIcon").objectReferenceValue = swordGO;
            hoverSO.FindProperty("showByDefault").boolValue = showSwordByDefault;
            hoverSO.ApplyModifiedProperties();

            swordGO.SetActive(showSwordByDefault);
        }

        return btn;
    }

    private static Sprite EnsureUiSprite(string assetPath, int maxSize)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                changed = true;
            }
            if (importer.maxTextureSize < maxSize)
            {
                importer.maxTextureSize = maxSize;
                changed = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static TMP_FontAsset ResolveVietnameseFont()
    {
        if (TMP_Settings.defaultFontAsset != null)
        {
            return TMP_Settings.defaultFontAsset;
        }

        string[] guids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
        if (guids.Length > 0)
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        return null;
    }

    private static void UpdateBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(MainMenuScenePath, true)
        };

        if (File.Exists(GameplayScenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(GameplayScenePath, true));
        }

        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
        {
            if (existing.path != MainMenuScenePath && existing.path != GameplayScenePath && File.Exists(existing.path))
            {
                scenes.Add(existing);
            }
        }

        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log($"[MainMenuSetup] Build Settings updated ({scenes.Count} scenes, index 0 = {MainMenuScenePath}).");
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFull(RectTransform rt, Vector2 offsetMin = default, Vector2 offsetMax = default)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }
}
