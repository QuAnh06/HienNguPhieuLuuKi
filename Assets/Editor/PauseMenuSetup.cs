using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class PauseMenuSetup
{
    private const string UiSpriteDir = "Assets/Sprites/UI";
    private const string UiPrefabDir = "Assets/Prefabs/UI";
    private const string PausePrefabPath = "Assets/Prefabs/UI/PauseCanvas.prefab";
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Tools/Setup Pause Menu")]
    public static void SetupPauseMenu()
    {
        Debug.Log("[PauseMenuSetup] Starting Pause Menu setup...");

        if (!Directory.Exists(UiPrefabDir)) Directory.CreateDirectory(UiPrefabDir);

        // 1. Configure 9-slice sprite borders for wood buttons so Image.Type.Sliced works cleanly
        Sprite btnNormal = EnsureSlicedSprite($"{UiSpriteDir}/btn_wood_normal.png", new Vector4(180f, 140f, 180f, 140f));
        Sprite btnPressed = EnsureSlicedSprite($"{UiSpriteDir}/btn_wood_pressed.png", new Vector4(180f, 160f, 180f, 160f));
        Sprite bannerSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSpriteDir}/banner_title.png");

        if (btnNormal == null || btnPressed == null || bannerSprite == null)
        {
            Debug.LogError("[PauseMenuSetup] Missing required wood UI sprites in Assets/Sprites/UI/!");
            return;
        }

        TMP_FontAsset font = ResolveVietnameseFont();

        // 2. Build PauseCanvas hierarchy & save as Prefab
        GameObject root = new GameObject("PauseCanvas", typeof(RectTransform));
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        root.AddComponent<GraphicRaycaster>();
        PauseMenuController controller = root.AddComponent<PauseMenuController>();

        // Top-Right PauseButton (||) - Sliced mode
        Button pauseBtn = CreateWoodButton(
            "PauseButton", root.transform, "||",
            new Vector2(64f, 64f), 26f, Image.Type.Sliced, 8f,
            btnNormal, btnPressed, font);
        RectTransform pauseRT = pauseBtn.GetComponent<RectTransform>();
        pauseRT.anchorMin = new Vector2(1f, 1f);
        pauseRT.anchorMax = new Vector2(1f, 1f);
        pauseRT.pivot = new Vector2(1f, 1f);
        pauseRT.anchoredPosition = new Vector2(-20f, -20f);

        // PausePanel (Full-screen dim Alpha = 180, disabled by default)
        GameObject pausePanel = CreateUiObject("PausePanel", root.transform);
        StretchFull(pausePanel.GetComponent<RectTransform>());
        Image dimImg = pausePanel.AddComponent<Image>();
        dimImg.color = new Color32(0, 0, 0, 180);
        dimImg.raycastTarget = true;

        // Centered Wood Frame (banner_title)
        GameObject frameGO = CreateUiObject("WoodFrame", pausePanel.transform);
        RectTransform frameRT = frameGO.GetComponent<RectTransform>();
        frameRT.anchorMin = new Vector2(0.5f, 0.5f);
        frameRT.anchorMax = new Vector2(0.5f, 0.5f);
        frameRT.sizeDelta = new Vector2(540f, 500f);
        frameRT.anchoredPosition = Vector2.zero;

        Image frameImg = frameGO.AddComponent<Image>();
        frameImg.sprite = bannerSprite;
        frameImg.preserveAspect = false;

        // Title: "TẠM DỪNG"
        GameObject titleGO = CreateUiObject("TitleText", frameGO.transform);
        RectTransform titleRT = titleGO.GetComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0.5f, 1f);
        titleRT.anchorMax = new Vector2(0.5f, 1f);
        titleRT.sizeDelta = new Vector2(420f, 54f);
        titleRT.anchoredPosition = new Vector2(0f, -78f);

        TextMeshProUGUI titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text = "TẠM DỪNG";
        titleTMP.fontSize = 34f;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.color = new Color(1f, 0.85f, 0.20f, 1f);
        titleTMP.outlineWidth = 0.24f;
        titleTMP.outlineColor = new Color32(30, 15, 5, 255);
        if (font != null) titleTMP.font = font;

        // 3 Vertical Buttons: TIẾP TỤC, CHƠI LẠI, THOÁT
        GameObject btnContainer = CreateUiObject("ButtonsContainer", frameGO.transform);
        RectTransform containerRT = btnContainer.GetComponent<RectTransform>();
        containerRT.anchorMin = new Vector2(0.5f, 0.5f);
        containerRT.anchorMax = new Vector2(0.5f, 0.5f);
        containerRT.sizeDelta = new Vector2(320f, 270f);
        containerRT.anchoredPosition = new Vector2(0f, -34f);

        VerticalLayoutGroup vlg = btnContainer.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 16f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        Button resumeBtn = CreateWoodButton(
            "ResumeButton", btnContainer.transform, "TIẾP TỤC",
            new Vector2(300f, 84f), 28f, Image.Type.Simple, 1f,
            btnNormal, btnPressed, font);

        Button restartBtn = CreateWoodButton(
            "RestartButton", btnContainer.transform, "CHƠI LẠI",
            new Vector2(300f, 84f), 28f, Image.Type.Simple, 1f,
            btnNormal, btnPressed, font);

        Button exitBtn = CreateWoodButton(
            "ExitButton", btnContainer.transform, "THOÁT",
            new Vector2(300f, 84f), 28f, Image.Type.Simple, 1f,
            btnNormal, btnPressed, font);

        pausePanel.SetActive(false);

        // Wire PauseMenuController references
        SerializedObject ctrlSO = new SerializedObject(controller);
        ctrlSO.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
        ctrlSO.FindProperty("pauseButton").objectReferenceValue = pauseBtn;
        ctrlSO.FindProperty("pausePanel").objectReferenceValue = pausePanel;
        ctrlSO.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
        ctrlSO.FindProperty("restartButton").objectReferenceValue = restartBtn;
        ctrlSO.FindProperty("exitButton").objectReferenceValue = exitBtn;
        ctrlSO.ApplyModifiedProperties();

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PausePrefabPath);
        Object.DestroyImmediate(root);

        // 3. Place PauseCanvas prefab into SampleScene
        Scene sampleScene = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
        PauseMenuController[] existing = Object.FindObjectsByType<PauseMenuController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var item in existing)
        {
            Object.DestroyImmediate(item.gameObject);
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(savedPrefab, sampleScene);
        instance.name = "PauseCanvas";
        EditorSceneManager.MarkSceneDirty(sampleScene);
        EditorSceneManager.SaveScene(sampleScene);

        AssetDatabase.SaveAssets();
        Debug.Log("[PauseMenuSetup] Pause Menu setup completed successfully!");
    }

    private static Button CreateWoodButton(
        string name,
        Transform parent,
        string labelText,
        Vector2 size,
        float fontSize,
        Image.Type imageType,
        float ppuMultiplier,
        Sprite normalSprite,
        Sprite pressedSprite,
        TMP_FontAsset font)
    {
        GameObject btnGO = CreateUiObject(name, parent);
        btnGO.GetComponent<RectTransform>().sizeDelta = size;

        Image img = btnGO.AddComponent<Image>();
        img.sprite = normalSprite;
        img.type = imageType;
        img.pixelsPerUnitMultiplier = ppuMultiplier;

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

        GameObject labelGO = CreateUiObject("Label", btnGO.transform);
        StretchFull(labelGO.GetComponent<RectTransform>(), new Vector2(8f, 4f), new Vector2(-8f, -4f));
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

        return btn;
    }

    private static Sprite EnsureSlicedSprite(string assetPath, Vector4 border)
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
            if (importer.spriteBorder != border)
            {
                importer.spriteBorder = border;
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
        if (TMP_Settings.defaultFontAsset != null) return TMP_Settings.defaultFontAsset;
        string[] guids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
        if (guids.Length > 0)
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
        return null;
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
