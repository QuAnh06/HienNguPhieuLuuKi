using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class EndGameSetup
{
    private const string UiSpriteDir = "Assets/Sprites/UI";
    private const string UiPrefabDir = "Assets/Prefabs/UI";
    private const string EndGamePrefabPath = "Assets/Prefabs/UI/EndGameCanvas.prefab";
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Tools/Setup EndGame Screens")]
    public static void SetupEndGameScreens()
    {
        Debug.Log("[EndGameSetup] Starting EndGame Screens setup...");

        if (!Directory.Exists(UiPrefabDir)) Directory.CreateDirectory(UiPrefabDir);

        Sprite btnNormal = LoadSubSprite($"{UiSpriteDir}/btn_wood_normal.png", "btn_wood_normal_0");
        Sprite btnPressed = LoadSubSprite($"{UiSpriteDir}/btn_wood_pressed.png", "btn_wood_pressed_0");
        Sprite bannerSprite = LoadSubSprite($"{UiSpriteDir}/banner_title.png", "banner_title_0");

        if (btnNormal == null || btnPressed == null || bannerSprite == null)
        {
            Debug.LogError("[EndGameSetup] Missing required UI sprites in Assets/Sprites/UI/!");
            return;
        }

        TMP_FontAsset font = ResolveVietnameseFont();

        // Build EndGameCanvas root
        GameObject root = new GameObject("EndGameCanvas", typeof(RectTransform));
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        root.AddComponent<GraphicRaycaster>();
        GameEndController controller = root.AddComponent<GameEndController>();

        // 1. VictoryPanel
        GameObject victoryPanel = BuildResultPanel(
            "VictoryPanel",
            root.transform,
            new Color32(28, 22, 0, 180),        // Black-gold tint, Alpha = 180
            Color.white,                         // Bright wood frame
            new Color32(52, 199, 89, 255),       // Green HeaderRibbon (#34C759)
            "CHIẾN THẮNG!",
            "Bạn đã tiêu diệt toàn bộ quái vật!",
            bannerSprite,
            btnNormal,
            btnPressed,
            font,
            out Transform victoryFrame,
            out Button victoryRestartBtn,
            out Button victoryMenuBtn);

        // 2. GameOverPanel
        GameObject gameOverPanel = BuildResultPanel(
            "GameOverPanel",
            root.transform,
            new Color32(45, 0, 0, 200),          // Dark crimson tint, Alpha = 200
            new Color(0.75f, 0.68f, 0.68f, 1f),  // Slightly darkened wood frame
            new Color32(255, 59, 48, 255),       // Red HeaderRibbon (#FF3B30)
            "BẠN ĐÃ CHẾT",
            "Bạn đã bị quái vật hạ gục!",
            bannerSprite,
            btnNormal,
            btnPressed,
            font,
            out Transform gameOverFrame,
            out Button gameOverRestartBtn,
            out Button gameOverMenuBtn);

        victoryPanel.SetActive(false);
        gameOverPanel.SetActive(false);

        // Wire GameEndController
        SerializedObject ctrlSO = new SerializedObject(controller);
        ctrlSO.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
        ctrlSO.FindProperty("victoryDelaySeconds").floatValue = 0.8f;
        ctrlSO.FindProperty("victoryPanel").objectReferenceValue = victoryPanel;
        ctrlSO.FindProperty("victoryFrame").objectReferenceValue = victoryFrame;
        ctrlSO.FindProperty("victoryRestartButton").objectReferenceValue = victoryRestartBtn;
        ctrlSO.FindProperty("victoryMenuButton").objectReferenceValue = victoryMenuBtn;
        ctrlSO.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
        ctrlSO.FindProperty("gameOverFrame").objectReferenceValue = gameOverFrame;
        ctrlSO.FindProperty("gameOverRestartButton").objectReferenceValue = gameOverRestartBtn;
        ctrlSO.FindProperty("gameOverMenuButton").objectReferenceValue = gameOverMenuBtn;
        ctrlSO.ApplyModifiedProperties();

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, EndGamePrefabPath);
        Object.DestroyImmediate(root);

        // Place in SampleScene
        Scene sampleScene = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
        GameEndController[] existing = Object.FindObjectsByType<GameEndController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var item in existing)
        {
            Object.DestroyImmediate(item.gameObject);
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(savedPrefab, sampleScene);
        instance.name = "EndGameCanvas";
        EditorSceneManager.MarkSceneDirty(sampleScene);
        EditorSceneManager.SaveScene(sampleScene);

        AssetDatabase.SaveAssets();
        Debug.Log("[EndGameSetup] EndGame Screens setup completed successfully!");
    }

    private static GameObject BuildResultPanel(
        string panelName,
        Transform parent,
        Color32 overlayColor,
        Color frameTint,
        Color32 ribbonColor,
        string titleText,
        string descText,
        Sprite bannerSprite,
        Sprite btnNormal,
        Sprite btnPressed,
        TMP_FontAsset font,
        out Transform frameTransform,
        out Button restartButton,
        out Button menuButton)
    {
        GameObject panel = CreateUiObject(panelName, parent);
        StretchFull(panel.GetComponent<RectTransform>());

        Image overlayImg = panel.AddComponent<Image>();
        overlayImg.color = overlayColor;
        overlayImg.raycastTarget = true;

        // Centered WoodFrame
        GameObject frameGO = CreateUiObject("WoodFrame", panel.transform);
        RectTransform frameRT = frameGO.GetComponent<RectTransform>();
        frameRT.anchorMin = new Vector2(0.5f, 0.5f);
        frameRT.anchorMax = new Vector2(0.5f, 0.5f);
        frameRT.sizeDelta = new Vector2(580f, 450f);
        frameRT.anchoredPosition = Vector2.zero;
        frameTransform = frameGO.transform;

        Image frameImg = frameGO.AddComponent<Image>();
        frameImg.sprite = bannerSprite;
        frameImg.color = frameTint;
        frameImg.preserveAspect = false;

        // HeaderRibbon overlapping top edge of WoodFrame
        GameObject ribbonGO = CreateUiObject("HeaderRibbon", frameGO.transform);
        RectTransform ribbonRT = ribbonGO.GetComponent<RectTransform>();
        ribbonRT.anchorMin = new Vector2(0.5f, 1f);
        ribbonRT.anchorMax = new Vector2(0.5f, 1f);
        ribbonRT.sizeDelta = new Vector2(390f, 76f);
        ribbonRT.anchoredPosition = new Vector2(0f, -12f);

        Image ribbonImg = ribbonGO.AddComponent<Image>();
        ribbonImg.sprite = btnNormal;
        ribbonImg.type = Image.Type.Sliced;
        ribbonImg.pixelsPerUnitMultiplier = 6.5f;
        ribbonImg.color = ribbonColor;

        // TitleText inside HeaderRibbon (White + Thick Black Outline + Underlay shadow)
        GameObject titleGO = CreateUiObject("TitleText", ribbonGO.transform);
        StretchFull(titleGO.GetComponent<RectTransform>(), new Vector2(16f, 6f), new Vector2(-16f, -6f));
        TextMeshProUGUI titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text = titleText;
        titleTMP.fontSize = 34f;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.color = Color.white;
        titleTMP.outlineWidth = 0.28f;
        titleTMP.outlineColor = new Color32(15, 8, 4, 255);
        titleTMP.raycastTarget = false;
        if (font != null) titleTMP.font = font;

        // Enable Underlay drop shadow safely on shared/default TMP material
        if (titleTMP.fontSharedMaterial != null)
        {
            Material mat = new Material(titleTMP.fontSharedMaterial);
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.85f));
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.5f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.2f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.2f);
            titleTMP.fontMaterial = mat;
        }

        // Description Text
        GameObject descGO = CreateUiObject("DescText", frameGO.transform);
        RectTransform descRT = descGO.GetComponent<RectTransform>();
        descRT.anchorMin = new Vector2(0.5f, 0.5f);
        descRT.anchorMax = new Vector2(0.5f, 0.5f);
        descRT.sizeDelta = new Vector2(460f, 70f);
        descRT.anchoredPosition = new Vector2(0f, 75f);

        TextMeshProUGUI descTMP = descGO.AddComponent<TextMeshProUGUI>();
        descTMP.text = descText;
        descTMP.fontSize = 24f;
        descTMP.fontStyle = FontStyles.Bold;
        descTMP.alignment = TextAlignmentOptions.Center;
        descTMP.color = new Color(0.98f, 0.95f, 0.86f, 1f);
        descTMP.outlineWidth = 0.18f;
        descTMP.outlineColor = new Color32(25, 12, 4, 255);
        descTMP.raycastTarget = false;
        if (font != null) descTMP.font = font;

        // 2 Wood Buttons (Sliced) stacked vertically
        GameObject btnContainer = CreateUiObject("ButtonsContainer", frameGO.transform);
        RectTransform containerRT = btnContainer.GetComponent<RectTransform>();
        containerRT.anchorMin = new Vector2(0.5f, 0.5f);
        containerRT.anchorMax = new Vector2(0.5f, 0.5f);
        containerRT.sizeDelta = new Vector2(320f, 190f);
        containerRT.anchoredPosition = new Vector2(0f, -65f);

        VerticalLayoutGroup vlg = btnContainer.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 18f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        restartButton = CreateSlicedButton("RestartButton", btnContainer.transform, "CHƠI LẠI",
            new Vector2(290f, 74f), 27f, btnNormal, btnPressed, font);

        menuButton = CreateSlicedButton("MenuButton", btnContainer.transform, "VỀ MENU",
            new Vector2(290f, 74f), 27f, btnNormal, btnPressed, font);

        return panel;
    }

    private static Button CreateSlicedButton(
        string name,
        Transform parent,
        string labelText,
        Vector2 size,
        float fontSize,
        Sprite normalSprite,
        Sprite pressedSprite,
        TMP_FontAsset font)
    {
        GameObject btnGO = CreateUiObject(name, parent);
        btnGO.GetComponent<RectTransform>().sizeDelta = size;

        Image img = btnGO.AddComponent<Image>();
        img.sprite = normalSprite;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 6.5f;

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

    private static Sprite LoadSubSprite(string assetPath, string subSpriteName)
    {
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToArray();
        return sprites.FirstOrDefault(s => s.name == subSpriteName) ?? sprites.FirstOrDefault();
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
