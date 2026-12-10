using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Final1MapBuilder
{
    private const string SampleTemplateScenePath = "Assets/Scenes/SampleScene.unity";
    private const string ButtonMenuScenePath = "Assets/Scenes/buttonmenu.unity";
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string Final1ScenePath = "Assets/Scenes/final1.unity";

    private const string CustomSpritesDir1 = "Assets/Sprites/Final1Map";
    private const string CustomSpritesDir2 = "Assets/Sprites/Final2Map";
    private const string UiSpritesDir = "Assets/Sprites/UI";
    private const string AudioRootDir = "Assets/Audio";

    private const string GloomyVolumeProfilePath = "Assets/Sprites/Final1Map/Final1GloomyProfile.asset";
    private const string BrightVolumeProfilePath = "Assets/Sprites/Final2Map/Final2BrightProfile.asset";

    [MenuItem("Tools/Build Final1 & Map2 Campaign")]
    public static void BuildAllCampaignScenes()
    {
        ConfigureCustomSprites();
        ConfigureAudioImportSettings();
        BuildMap1GloomyScene();
        BuildMap2MainMenuScene();
        UpdateBuildSettings();

        // Leave MainMenu.unity open so pressing Play immediately starts from the Main Menu -> Map 2 flow
        EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
        Debug.Log("[Final1MapBuilder] Built full 2-stage campaign: MainMenu.unity (Map 2 Bright) -> Portal -> final1.unity (Map 1 Gloomy) -> Coming Soon Portal!");
    }

    // =========================================================================
    // STAGE 1: MainMenu.unity (Intro Menu Overlay + Bright Sunlit Map 2 + Slimes + Blue Portal -> final1)
    // =========================================================================
    public static void BuildMap2MainMenuScene()
    {
        Scene scene = EditorSceneManager.OpenScene(SampleTemplateScenePath, OpenSceneMode.Single);
        EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);

        CleanupTemplateObjects(scene);

        SharedSprites sp = LoadSharedSprites();
        SpriteRenderer ground2Sr = BuildFinal2Map(sp);

        // Camera Bounds covering 40x17 Map 2 (deep forest-green bg matching bg_mainmenu.png)
        SetupCameraAndBounds(ground2Sr.transform.parent.gameObject, ground2Sr.bounds,
            new Color(0.08f, 0.16f, 0.09f, 1f), 5.0f, out CinemachineCamera cmCam);

        // Bright Sunlit Daylight Atmosphere
        ApplyBrightMap2Atmosphere();

        // Player spawn on opening SW camp road
        GameObject playerObj = GameObject.Find("Player");
        if (playerObj != null)
        {
            playerObj.transform.position = new Vector3(-12.5f, -4.1f, 0f);
            ConfigurePlayerCollider(playerObj);
            if (cmCam != null) cmCam.Follow = playerObj.transform;
            Transform existingGlow = playerObj.transform.Find("PlayerLanternLight");
            if (existingGlow != null) Object.DestroyImmediate(existingGlow.gameObject);
            EditorUtility.SetDirty(playerObj);
        }

        // Enemies: Bright opening map -> 8 BlueSlimes!
        GameObject enemiesRoot = ResetEnemiesContainer();
        GameObject slimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/BlueSlime.prefab");

        SpawnPrefab(slimePrefab, enemiesRoot.transform, "BlueSlime_WestRoad", new Vector3(-9.0f, -2.5f, 0f));
        SpawnPrefab(slimePrefab, enemiesRoot.transform, "BlueSlime_NWCamp", new Vector3(-10.5f, 2.8f, 0f));
        SpawnPrefab(slimePrefab, enemiesRoot.transform, "BlueSlime_StoneRoad", new Vector3(-3.2f, -0.1f, 0f));
        SpawnPrefab(slimePrefab, enemiesRoot.transform, "BlueSlime_SouthMeadow", new Vector3(-4.8f, -2.0f, 0f));
        SpawnPrefab(slimePrefab, enemiesRoot.transform, "BlueSlime_EastBridge", new Vector3(5.2f, -3.2f, 0f));
        SpawnPrefab(slimePrefab, enemiesRoot.transform, "BlueSlime_SouthRuins", new Vector3(3.0f, -6.3f, 0f));
        SpawnPrefab(slimePrefab, enemiesRoot.transform, "BlueSlime_SECamp", new Vector3(12.6f, -3.4f, 0f));
        SpawnPrefab(slimePrefab, enemiesRoot.transform, "BlueSlime_NEPath", new Vector3(12.4f, 1.8f, 0f));

        // Replace GameEndController with StageEndGameController so killing all Slimes unlocks Portal instead of freezing on Victory
        SwapToStageEndGameController();

        // Build Notification Canvas (Toast) & Blue Pixel Portal at NE road end -> loads "final1"
        BuildPortalNotificationUI(false, out GameObject toastContainer, out TMP_Text toastText,
            out _, out _, out _, out _, out _);

        Sprite sprPortalBlue = LoadSprite(CustomSpritesDir2 + "/spr_portal_blue.png");
        CreatePortalObject(
            ground2Sr.transform.parent.gameObject,
            "Portal_ToMap1",
            sprPortalBlue,
            new Vector3(16.0f, 3.8f, 0f),
            new Vector3(0.95f, 0.95f, 1f),
            MapPortal.PortalAction.LoadScene,
            "final1",
            "Đang tiến vào Khu Rừng U Ám...",
            true,
            true,
            new Vector3(-7.4f, 2.0f, 0f),
            "Hãy vào cổng dịch chuyển",
            new Color(0.45f, 0.72f, 1.0f, 1f),
            new Color(0.24f, 0.88f, 1.0f, 1f),
            0.8f,
            2.1f,
            "Còn 8 quái",
            toastContainer, toastText,
            null, null, null, null, null);

        // Attach intro MainMenuCanvas from buttonmenu.unity on top (CHƠI hides Menu and plays Map 2 immediately)
        AttachStartMenuFromButtonMenu(scene);

        // Wire CampaignAudioManager, PlayerAudioBridge, and PausePanel Volume Sliders + Mute UI
        SetupCampaignAudioAndVolumeUI(playerObj);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        Debug.Log("[Final1MapBuilder] Saved Stage 1 (Map 2 Bright + MainMenu) -> " + MainMenuScenePath);
    }

    // =========================================================================
    // STAGE 2: final1.unity (Gloomy Dark Map 1 + Grape & Ghost + Dark Portal -> "Đang cập nhật")
    // =========================================================================
    public static void BuildMap1GloomyScene()
    {
        Scene scene = EditorSceneManager.OpenScene(SampleTemplateScenePath, OpenSceneMode.Single);
        EditorSceneManager.SaveScene(scene, Final1ScenePath);
        scene = EditorSceneManager.OpenScene(Final1ScenePath, OpenSceneMode.Single);

        CleanupTemplateObjects(scene);

        SharedSprites sp = LoadSharedSprites();
        SpriteRenderer ground1Sr = BuildFinal1Map(sp);

        // Camera Bounds covering 40x17 Map 1
        SetupCameraAndBounds(ground1Sr.transform.parent.gameObject, ground1Sr.bounds,
            new Color(0.03f, 0.05f, 0.07f, 1f), 5.0f, out CinemachineCamera cmCam);

        // Player spawn + soft lantern glow for dark forest readability
        GameObject playerObj = GameObject.Find("Player");
        if (playerObj != null)
        {
            playerObj.transform.position = new Vector3(-7.4f, 2.0f, 0f);
            ConfigurePlayerCollider(playerObj);
            if (cmCam != null) cmCam.Follow = playerObj.transform;

            Transform existingGlow = playerObj.transform.Find("PlayerLanternLight");
            if (existingGlow != null) Object.DestroyImmediate(existingGlow.gameObject);
            AddPointLight2D(playerObj, "PlayerLanternLight", Vector3.zero,
                new Color(0.92f, 0.84f, 0.68f, 1f), 0.72f, 0.8f, 4.8f, 0.65f);
            EditorUtility.SetDirty(playerObj);
        }

        // Gloomy Twilight Atmosphere (Global Light 2D, Final1GloomyProfile, haunted glows, mist)
        ApplyGloomyMap1Atmosphere(ground1Sr.transform.parent.gameObject);

        // Enemies: Gloomy Map 1 -> ONLY the 2 remaining enemy types: 4 Grape + 4 Ghost (0 Slimes!)
        GameObject enemiesRoot = ResetEnemiesContainer();
        GameObject ghostPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Ghost.prefab");
        GameObject grapePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Grape.prefab");

        SpawnPrefab(grapePrefab, enemiesRoot.transform, "Grape_WestMeadow", new Vector3(-4.0f, -1.0f, 0f));
        SpawnPrefab(grapePrefab, enemiesRoot.transform, "Grape_SouthCobble", new Vector3(-1.2f, -4.8f, 0f));
        SpawnPrefab(grapePrefab, enemiesRoot.transform, "Grape_EastBridge", new Vector3(2.8f, 4.2f, 0f));
        SpawnPrefab(grapePrefab, enemiesRoot.transform, "Grape_EastCrossroads", new Vector3(11.0f, 1.1f, 0f));
        SpawnPrefab(ghostPrefab, enemiesRoot.transform, "Ghost_SouthWestWoods", new Vector3(-8.4f, -3.5f, 0f));
        SpawnPrefab(ghostPrefab, enemiesRoot.transform, "Ghost_EastPath", new Vector3(15.2f, -1.8f, 0f));
        SpawnPrefab(ghostPrefab, enemiesRoot.transform, "Ghost_NERuins", new Vector3(14.8f, 4.8f, 0f));
        SpawnPrefab(ghostPrefab, enemiesRoot.transform, "Ghost_SERuins", new Vector3(13.5f, -5.2f, 0f));

        // Replace GameEndController with StageEndGameController so Player walks into Portal to see "Đang cập nhật"
        SwapToStageEndGameController();

        // Build Notification Canvas (Toast + "Đang cập nhật" Panel) & Dark Crimson Portal at East road end
        BuildPortalNotificationUI(true, out GameObject toastContainer, out TMP_Text toastText,
            out GameObject comingSoonPanel, out Transform comingSoonFrame,
            out Button closeBtn, out Button restartBtn, out Button menuBtn);

        // Return Portal back to Map 2 (MainMenu) kept cleanly on the open West road (-12.6, 2.0) — always open!
        Sprite sprPortalBlue = LoadSprite(CustomSpritesDir2 + "/spr_portal_blue.png");
        CreatePortalObject(
            ground1Sr.transform.parent.gameObject,
            "Portal_ReturnToMap2",
            sprPortalBlue,
            new Vector3(-12.6f, 2.0f, 0f),
            new Vector3(0.88f, 0.88f, 1f),
            MapPortal.PortalAction.LoadScene,
            "MainMenu",
            "Đang quay lại Khu Rừng Sáng...",
            false,
            true,
            new Vector3(13.2f, 3.3f, 0f),
            "Quay lại Map cũ",
            new Color(0.24f, 0.88f, 1.0f, 1f),
            new Color(0.24f, 0.88f, 1.0f, 1f),
            1.7f,
            1.9f,
            "Quay lại Map cũ",
            toastContainer, toastText,
            null, null, null, null, null);

        Sprite sprPortalDark = LoadSprite(CustomSpritesDir1 + "/spr_portal_dark.png");
        CreatePortalObject(
            ground1Sr.transform.parent.gameObject,
            "Portal_ComingSoon",
            sprPortalDark,
            new Vector3(17.6f, -4.3f, 0f),
            new Vector3(0.95f, 0.95f, 1f),
            MapPortal.PortalAction.ShowComingSoon,
            "",
            "",
            true,
            false,
            Vector3.zero,
            "Hãy vào cổng dịch chuyển",
            new Color(1.0f, 0.24f, 0.40f, 1f),
            new Color(1.0f, 0.32f, 0.48f, 1f),
            2.4f,
            3.6f,
            "Còn 8 quái",
            toastContainer, toastText,
            comingSoonPanel, comingSoonFrame, closeBtn, restartBtn, menuBtn);

        // Wire CampaignAudioManager, PlayerAudioBridge, and PausePanel Volume Sliders + Mute UI
        SetupCampaignAudioAndVolumeUI(playerObj);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, Final1ScenePath);
        Debug.Log("[Final1MapBuilder] Saved Stage 2 (Map 1 Gloomy + Coming Soon Portal) -> " + Final1ScenePath);
    }

    // =========================================================================
    // SHARED HELPERS: CLEANUP, CAMERA, PORTALS, UI, BUILD SETTINGS
    // =========================================================================
    private static void CleanupTemplateObjects(Scene scene)
    {
        foreach (GameObject rootObj in scene.GetRootGameObjects())
        {
            if (rootObj.name == "ForestMap" || rootObj.name == "Final1Map" || rootObj.name == "Final2Map" ||
                rootObj.name == "MainMenuCanvas" || rootObj.name == "PortalNotificationCanvas" ||
                rootObj.name == "Map2 Bright Volume" || rootObj.name == "ZoneAtmosphereController" ||
                (rootObj.name == "Ghost" && !rootObj.activeSelf))
            {
                Object.DestroyImmediate(rootObj);
            }
        }
    }

    private static GameObject ResetEnemiesContainer()
    {
        GameObject enemiesRoot = GameObject.Find("Enemies");
        if (enemiesRoot == null) enemiesRoot = new GameObject("Enemies");
        for (int i = enemiesRoot.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(enemiesRoot.transform.GetChild(i).gameObject);
        }
        return enemiesRoot;
    }

    private static void SetupCameraAndBounds(GameObject mapRoot, Bounds b, Color bgColor, float orthoSize, out CinemachineCamera cmCam)
    {
        GameObject boundsObj = CreateContainer(mapRoot, "CameraBounds");
        int ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");
        if (ignoreRaycastLayer >= 0) boundsObj.layer = ignoreRaycastLayer;
        PolygonCollider2D poly = boundsObj.AddComponent<PolygonCollider2D>();
        poly.isTrigger = true;
        poly.points = new Vector2[]
        {
            new Vector2(b.min.x, b.min.y),
            new Vector2(b.max.x, b.min.y),
            new Vector2(b.max.x, b.max.y),
            new Vector2(b.min.x, b.max.y)
        };

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.backgroundColor = bgColor;
            mainCam.transparencySortMode = TransparencySortMode.CustomAxis;
            mainCam.transparencySortAxis = new Vector3(0f, 1f, 0f);
            if (mainCam.TryGetComponent(out UniversalAdditionalCameraData camData))
            {
                camData.renderPostProcessing = true;
                EditorUtility.SetDirty(camData);
            }
        }

        cmCam = Object.FindAnyObjectByType<CinemachineCamera>();
        if (cmCam != null)
        {
            var lens = cmCam.Lens;
            lens.OrthographicSize = orthoSize;
            cmCam.Lens = lens;

            CinemachineConfiner2D confiner = cmCam.GetComponent<CinemachineConfiner2D>();
            if (confiner == null) confiner = cmCam.gameObject.AddComponent<CinemachineConfiner2D>();
            confiner.BoundingShape2D = poly;
            confiner.Damping = 0f;
            confiner.InvalidateBoundingShapeCache();
            EditorUtility.SetDirty(cmCam.gameObject);
        }
    }

    private static void SwapToStageEndGameController()
    {
        GameObject endCanvas = GameObject.Find("EndGameCanvas");
        if (endCanvas == null) return;

        GameObject victoryPanel = null;
        GameObject gameOverPanel = null;
        Transform gameOverFrame = null;
        Button restartBtn = null;
        Button menuBtn = null;

        GameEndController oldCtrl = endCanvas.GetComponent<GameEndController>();
        if (oldCtrl != null)
        {
            SerializedObject oldSo = new SerializedObject(oldCtrl);
            victoryPanel = oldSo.FindProperty("victoryPanel")?.objectReferenceValue as GameObject;
            gameOverPanel = oldSo.FindProperty("gameOverPanel")?.objectReferenceValue as GameObject;
            gameOverFrame = oldSo.FindProperty("gameOverFrame")?.objectReferenceValue as Transform;
            restartBtn = oldSo.FindProperty("gameOverRestartButton")?.objectReferenceValue as Button;
            menuBtn = oldSo.FindProperty("gameOverMenuButton")?.objectReferenceValue as Button;
            Object.DestroyImmediate(oldCtrl);
        }

        StageEndGameController stageCtrl = endCanvas.GetComponent<StageEndGameController>();
        if (stageCtrl == null) stageCtrl = endCanvas.AddComponent<StageEndGameController>();

        SerializedObject so = new SerializedObject(stageCtrl);
        so.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
        so.FindProperty("victoryPanel").objectReferenceValue = victoryPanel;
        so.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
        so.FindProperty("gameOverFrame").objectReferenceValue = gameOverFrame;
        so.FindProperty("gameOverRestartButton").objectReferenceValue = restartBtn;
        so.FindProperty("gameOverMenuButton").objectReferenceValue = menuBtn;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(endCanvas);
    }

    private static void CreatePortalObject(
        GameObject mapRoot,
        string name,
        Sprite portalSprite,
        Vector3 pos,
        Vector3 scale,
        MapPortal.PortalAction action,
        string targetScene,
        string transitionBanner,
        bool requireAllDead,
        bool useCustomArrivalSpawn,
        Vector3 arrivalSpawnPos,
        string customUnlockedLabel,
        Color lockedLightColor,
        Color unlockedLightColor,
        float lockedIntensity,
        float unlockedIntensity,
        string initialLabelText,
        GameObject toastContainer,
        TMP_Text toastText,
        GameObject comingSoonPanel,
        Transform comingSoonFrame,
        Button closeBtn,
        Button restartBtn,
        Button menuBtn)
    {
        GameObject portalObj = new GameObject(name);
        portalObj.transform.SetParent(mapRoot.transform, false);
        portalObj.transform.position = pos;
        portalObj.transform.localScale = scale;

        SpriteRenderer sr = portalObj.AddComponent<SpriteRenderer>();
        sr.sprite = portalSprite;
        sr.sortingLayerName = "Default";
        sr.sortingOrder = Mathf.RoundToInt(-pos.y * 10f) + 5;
        // Use Unlit 2D material so glowing dimensional portals pop vibrantly even in dark gloomy Map 1
        Shader unlitShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (unlitShader != null)
        {
            string matPath = action == MapPortal.PortalAction.ShowComingSoon
                ? CustomSpritesDir1 + "/PortalUnlit.mat"
                : CustomSpritesDir2 + "/PortalUnlit.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(unlitShader);
                AssetDatabase.CreateAsset(mat, matPath);
                AssetDatabase.SaveAssets();
            }
            sr.sharedMaterial = mat;
        }

        CircleCollider2D triggerCol = portalObj.AddComponent<CircleCollider2D>();
        triggerCol.isTrigger = true;
        triggerCol.radius = 1.15f;

        Light2D portalLight = AddPointLight2D(portalObj, "PortalGlow", Vector3.zero,
            lockedLightColor, lockedIntensity, 0.8f, 5.6f, 0.60f);

        // World-space floating label above portal (avoid setting outlineWidth in Edit Mode to prevent material leak)
        GameObject labelObj = new GameObject("PortalStatusLabel");
        labelObj.transform.SetParent(portalObj.transform, false);
        labelObj.transform.localPosition = new Vector3(0f, 2.4f, 0f);
        TextMeshPro tmp = labelObj.AddComponent<TextMeshPro>();
        tmp.text = initialLabelText;
        tmp.fontSize = 3.0f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.85f, 0.58f, 1f);
        tmp.sortingLayerID = 0;
        tmp.sortingOrder = 120;
        if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
        labelObj.GetComponent<RectTransform>().sizeDelta = new Vector2(8f, 1.5f);

        MapPortal portal = portalObj.AddComponent<MapPortal>();
        SerializedObject so = new SerializedObject(portal);
        so.FindProperty("portalAction").enumValueIndex = (int)action;
        so.FindProperty("targetSceneName").stringValue = targetScene;
        so.FindProperty("transitionBannerText").stringValue = transitionBanner;
        so.FindProperty("requireAllEnemiesDefeated").boolValue = requireAllDead;
        so.FindProperty("useCustomArrivalSpawn").boolValue = useCustomArrivalSpawn;
        so.FindProperty("arrivalSpawnPosition").vector3Value = arrivalSpawnPos;
        so.FindProperty("customUnlockedLabel").stringValue = customUnlockedLabel;
        so.FindProperty("portalRenderer").objectReferenceValue = sr;
        so.FindProperty("portalLight").objectReferenceValue = portalLight;
        so.FindProperty("worldStatusLabel").objectReferenceValue = tmp;
        so.FindProperty("lockedLightColor").colorValue = lockedLightColor;
        so.FindProperty("unlockedLightColor").colorValue = unlockedLightColor;
        so.FindProperty("lockedLightIntensity").floatValue = lockedIntensity;
        so.FindProperty("unlockedLightIntensity").floatValue = unlockedIntensity;
        so.FindProperty("toastContainer").objectReferenceValue = toastContainer;
        so.FindProperty("toastText").objectReferenceValue = toastText;
        so.FindProperty("comingSoonPanel").objectReferenceValue = comingSoonPanel;
        so.FindProperty("comingSoonFrame").objectReferenceValue = comingSoonFrame;
        so.FindProperty("closeComingSoonButton").objectReferenceValue = closeBtn;
        so.FindProperty("restartButton").objectReferenceValue = restartBtn;
        so.FindProperty("mainMenuButton").objectReferenceValue = menuBtn;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(portalObj);
    }

    private static void BuildPortalNotificationUI(
        bool includeComingSoonPanel,
        out GameObject toastContainer,
        out TMP_Text toastText,
        out GameObject comingSoonPanel,
        out Transform comingSoonFrame,
        out Button closeBtn,
        out Button restartBtn,
        out Button menuBtn)
    {
        comingSoonPanel = null;
        comingSoonFrame = null;
        closeBtn = null;
        restartBtn = null;
        menuBtn = null;

        TMP_FontAsset vnFont = TMP_Settings.defaultFontAsset;
        Sprite btnWoodNormal = LoadSprite($"{UiSpritesDir}/btn_wood_normal.png");
        Sprite btnWoodPressed = LoadSprite($"{UiSpritesDir}/btn_wood_pressed.png");
        Sprite bannerWood = LoadSprite($"{UiSpritesDir}/banner_title.png");

        GameObject canvasGO = new GameObject("PortalNotificationCanvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        // --- Toast Banner (top-center) ---
        toastContainer = new GameObject("PortalToast", typeof(RectTransform));
        toastContainer.transform.SetParent(canvasGO.transform, false);
        RectTransform trt = toastContainer.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0.5f, 1f);
        trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -26f);
        trt.sizeDelta = new Vector2(740f, 64f);
        Image toastBg = toastContainer.AddComponent<Image>();
        toastBg.color = new Color(0.08f, 0.06f, 0.12f, 0.88f);
        toastBg.raycastTarget = false;

        GameObject toastTextGO = new GameObject("ToastText", typeof(RectTransform));
        toastTextGO.transform.SetParent(toastContainer.transform, false);
        StretchRect(toastTextGO.GetComponent<RectTransform>(), 20f, 8f);
        TextMeshProUGUI tTmp = toastTextGO.AddComponent<TextMeshProUGUI>();
        tTmp.text = "Cần tiêu diệt hết quái vật để mở cổng!";
        tTmp.fontSize = 26f;
        tTmp.fontStyle = FontStyles.Bold;
        tTmp.alignment = TextAlignmentOptions.Center;
        tTmp.color = new Color(1f, 0.84f, 0.45f, 1f);
        tTmp.raycastTarget = false;
        if (vnFont != null) tTmp.font = vnFont;
        toastText = tTmp;
        toastContainer.SetActive(false);

        if (!includeComingSoonPanel) return;

        // --- Coming Soon Modal Panel ("ĐANG CẬP NHẬT") ---
        comingSoonPanel = new GameObject("ComingSoonPanel", typeof(RectTransform));
        comingSoonPanel.transform.SetParent(canvasGO.transform, false);
        StretchRect(comingSoonPanel.GetComponent<RectTransform>(), 0f, 0f);
        Image dimmer = comingSoonPanel.AddComponent<Image>();
        dimmer.color = new Color(0.02f, 0.02f, 0.06f, 0.78f);

        GameObject frameGO = new GameObject("ComingSoonFrame", typeof(RectTransform));
        frameGO.transform.SetParent(comingSoonPanel.transform, false);
        RectTransform frt = frameGO.GetComponent<RectTransform>();
        frt.anchorMin = new Vector2(0.5f, 0.5f);
        frt.anchorMax = new Vector2(0.5f, 0.5f);
        frt.sizeDelta = new Vector2(640f, 400f);
        Image frameBg = frameGO.AddComponent<Image>();
        if (bannerWood != null)
        {
            frameBg.sprite = bannerWood;
            frameBg.color = Color.white;
        }
        else
        {
            frameBg.color = new Color(0.16f, 0.11f, 0.09f, 0.96f);
        }
        comingSoonFrame = frameGO.transform;

        // Title: "ĐANG CẬP NHẬT"
        GameObject headerGO = new GameObject("HeaderText", typeof(RectTransform));
        headerGO.transform.SetParent(frameGO.transform, false);
        RectTransform hrt = headerGO.GetComponent<RectTransform>();
        hrt.anchorMin = new Vector2(0.5f, 1f);
        hrt.anchorMax = new Vector2(0.5f, 1f);
        hrt.anchoredPosition = new Vector2(0f, -86f);
        hrt.sizeDelta = new Vector2(540f, 70f);
        TextMeshProUGUI hTmp = headerGO.AddComponent<TextMeshProUGUI>();
        hTmp.text = "ĐANG CẬP NHẬT";
        hTmp.fontSize = 44f;
        hTmp.fontStyle = FontStyles.Bold;
        hTmp.alignment = TextAlignmentOptions.Center;
        hTmp.color = new Color(1f, 0.86f, 0.32f, 1f);
        if (vnFont != null) hTmp.font = vnFont;

        // Body message
        GameObject bodyGO = new GameObject("BodyText", typeof(RectTransform));
        bodyGO.transform.SetParent(frameGO.transform, false);
        RectTransform brt = bodyGO.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 0.5f);
        brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = new Vector2(0f, 14f);
        brt.sizeDelta = new Vector2(500f, 100f);
        TextMeshProUGUI bTmp = bodyGO.AddComponent<TextMeshProUGUI>();
        bTmp.text = "Khu vực tiếp theo đang được phát triển.\nCảm ơn bạn đã chinh phục Khu Rừng U Ám!";
        bTmp.fontSize = 24f;
        bTmp.alignment = TextAlignmentOptions.Center;
        bTmp.color = new Color(0.95f, 0.92f, 0.86f, 1f);
        if (vnFont != null) bTmp.font = vnFont;

        // Buttons row
        GameObject rowGO = new GameObject("ButtonsRow", typeof(RectTransform));
        rowGO.transform.SetParent(frameGO.transform, false);
        RectTransform rrt = rowGO.GetComponent<RectTransform>();
        rrt.anchorMin = new Vector2(0.5f, 0f);
        rrt.anchorMax = new Vector2(0.5f, 0f);
        rrt.anchoredPosition = new Vector2(0f, 88f);
        rrt.sizeDelta = new Vector2(520f, 64f);
        HorizontalLayoutGroup hlg = rowGO.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 16f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        closeBtn = CreateWoodButton(rowGO.transform, "ContinueButton", "ĐÓNG", btnWoodNormal, btnWoodPressed, vnFont);
        restartBtn = CreateWoodButton(rowGO.transform, "RestartButton", "CHƠI LẠI", btnWoodNormal, btnWoodPressed, vnFont);
        menuBtn = CreateWoodButton(rowGO.transform, "MenuButton", "VỀ MENU", btnWoodNormal, btnWoodPressed, vnFont);

        comingSoonPanel.SetActive(false);
    }

    private static Button CreateWoodButton(Transform parent, string name, string label, Sprite normalSprite, Sprite pressedSprite, TMP_FontAsset font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        if (normalSprite != null) img.sprite = normalSprite;
        else img.color = new Color(0.45f, 0.28f, 0.16f, 1f);

        Button btn = go.AddComponent<Button>();
        if (normalSprite != null && pressedSprite != null)
        {
            btn.transition = Selectable.Transition.SpriteSwap;
            SpriteState state = new SpriteState { pressedSprite = pressedSprite };
            btn.spriteState = state;
        }

        GameObject txtGO = new GameObject("Label", typeof(RectTransform));
        txtGO.transform.SetParent(go.transform, false);
        StretchRect(txtGO.GetComponent<RectTransform>(), 8f, 4f);
        TextMeshProUGUI tmp = txtGO.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 21f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.95f, 0.85f, 1f);
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;

        return btn;
    }

    private static void StretchRect(RectTransform rt, float padX, float padY)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padX, padY);
        rt.offsetMax = new Vector2(-padX, -padY);
    }

    private static void UpdateBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(MainMenuScenePath, true),
            new EditorBuildSettingsScene(Final1ScenePath, true)
        };

        if (File.Exists(SampleTemplateScenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(SampleTemplateScenePath, true));
        }

        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
        {
            if (existing.path != MainMenuScenePath && existing.path != Final1ScenePath &&
                existing.path != SampleTemplateScenePath && File.Exists(existing.path))
            {
                scenes.Add(existing);
            }
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // =========================================================================
    // ATMOSPHERE PROFILES (Bright Sunlit Map 2 vs Gloomy Twilight Map 1)
    // =========================================================================
    private static void ApplyBrightMap2Atmosphere()
    {
        // Lush emerald-forest daylight matching Assets/Sprites/UI/bg_mainmenu.png
        GameObject globalLightObj = GameObject.Find("Global Light 2D");
        if (globalLightObj != null && globalLightObj.TryGetComponent(out Light2D globalLight))
        {
            globalLight.color = new Color(0.94f, 0.98f, 0.90f, 1f);
            globalLight.intensity = 0.90f;
            EditorUtility.SetDirty(globalLight);
        }

        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(BrightVolumeProfilePath) != null)
        {
            AssetDatabase.DeleteAsset(BrightVolumeProfilePath);
        }
        VolumeProfile brightProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(brightProfile, BrightVolumeProfilePath);

        ColorAdjustments colorAdj = brightProfile.Add<ColorAdjustments>(true);
        colorAdj.postExposure.value = -0.04f;
        colorAdj.contrast.value = 10f;
        colorAdj.saturation.value = -4f;
        colorAdj.colorFilter.value = new Color(0.96f, 0.99f, 0.94f, 1f);
        colorAdj.hueShift.overrideState = false;
        AssetDatabase.AddObjectToAsset(colorAdj, brightProfile);

        SplitToning splitToning = brightProfile.Add<SplitToning>(true);
        splitToning.shadows.value = new Color(0.24f, 0.42f, 0.34f, 1f);
        splitToning.highlights.value = new Color(1.00f, 0.96f, 0.78f, 1f);
        splitToning.balance.value = 10f;
        AssetDatabase.AddObjectToAsset(splitToning, brightProfile);

        Bloom bloom = brightProfile.Add<Bloom>(true);
        bloom.threshold.value = 0.85f;
        bloom.intensity.value = 0.45f;
        bloom.scatter.value = 0.62f;
        bloom.clamp.overrideState = false;
        bloom.tint.overrideState = false;
        bloom.highQualityFiltering.overrideState = false;
        bloom.downscale.overrideState = false;
        bloom.maxIterations.overrideState = false;
        AssetDatabase.AddObjectToAsset(bloom, brightProfile);

        Vignette vignette = brightProfile.Add<Vignette>(true);
        vignette.color.value = new Color(0.04f, 0.09f, 0.05f, 1f);
        vignette.intensity.value = 0.18f;
        vignette.smoothness.value = 0.55f;
        vignette.rounded.value = false;
        vignette.center.overrideState = false;
        AssetDatabase.AddObjectToAsset(vignette, brightProfile);

        EditorUtility.SetDirty(brightProfile);
        AssetDatabase.SaveAssets();

        GameObject volObj = GameObject.Find("Global Volume");
        if (volObj != null && volObj.TryGetComponent(out Volume volume))
        {
            volume.isGlobal = true;
            volume.weight = 1f;
            volume.sharedProfile = brightProfile;
            EditorUtility.SetDirty(volume);
        }
    }

    private static void ApplyGloomyMap1Atmosphere(GameObject mapRoot)
    {
        GameObject globalLightObj = GameObject.Find("Global Light 2D");
        if (globalLightObj != null && globalLightObj.TryGetComponent(out Light2D globalLight))
        {
            globalLight.color = new Color(0.42f, 0.50f, 0.70f, 1f);
            globalLight.intensity = 0.36f;
            EditorUtility.SetDirty(globalLight);
        }

        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(GloomyVolumeProfilePath) != null)
        {
            AssetDatabase.DeleteAsset(GloomyVolumeProfilePath);
        }
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, GloomyVolumeProfilePath);

        ColorAdjustments colorAdj = profile.Add<ColorAdjustments>(true);
        colorAdj.postExposure.value = -0.35f;
        colorAdj.contrast.value = 18f;
        colorAdj.saturation.value = -28f;
        colorAdj.colorFilter.value = new Color(0.84f, 0.89f, 0.98f, 1f);
        colorAdj.hueShift.overrideState = false;
        AssetDatabase.AddObjectToAsset(colorAdj, profile);

        Vignette vignette = profile.Add<Vignette>(true);
        vignette.color.value = new Color(0.03f, 0.04f, 0.09f, 1f);
        vignette.intensity.value = 0.42f;
        vignette.smoothness.value = 0.48f;
        vignette.rounded.value = false;
        vignette.center.overrideState = false;
        AssetDatabase.AddObjectToAsset(vignette, profile);

        SplitToning splitToning = profile.Add<SplitToning>(true);
        splitToning.shadows.value = new Color(0.24f, 0.33f, 0.52f, 1f);
        splitToning.highlights.value = new Color(0.82f, 0.78f, 0.72f, 1f);
        splitToning.balance.value = -22f;
        AssetDatabase.AddObjectToAsset(splitToning, profile);

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.value = 0.85f;
        bloom.intensity.value = 0.65f;
        bloom.scatter.value = 0.65f;
        bloom.clamp.overrideState = false;
        bloom.tint.overrideState = false;
        bloom.highQualityFiltering.overrideState = false;
        bloom.downscale.overrideState = false;
        bloom.maxIterations.overrideState = false;
        AssetDatabase.AddObjectToAsset(bloom, profile);

        FilmGrain grain = profile.Add<FilmGrain>(true);
        grain.type.value = FilmGrainLookup.Medium1;
        grain.intensity.value = 0.16f;
        grain.response.value = 0.7f;
        grain.texture.overrideState = false;
        AssetDatabase.AddObjectToAsset(grain, profile);

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();

        GameObject volObj = GameObject.Find("Global Volume");
        if (volObj != null && volObj.TryGetComponent(out Volume volume))
        {
            volume.isGlobal = true;
            volume.weight = 1f;
            volume.sharedProfile = profile;
            EditorUtility.SetDirty(volume);
        }

        // Local atmosphere lights in Map 1 (bridges are now lit directly by real animated Torches!)
        GameObject lightsRoot = CreateContainer(mapRoot, "AtmosphereLights");
        AddPointLight2D(lightsRoot, "Light_StoneRing_NE", new Vector3(15.6f, 4.5f, 0f),
            new Color(1f, 0.54f, 0.18f, 1f), 1.8f, 0.8f, 5.2f, 0.65f);
        AddPointLight2D(lightsRoot, "Light_Haunted_NE", new Vector3(17.2f, 4.7f, 0f),
            new Color(0.38f, 0.68f, 1f, 1f), 0.95f, 0.6f, 4.8f, 0.7f);
        AddPointLight2D(lightsRoot, "Light_Haunted_SE", new Vector3(13.0f, -5.6f, 0f),
            new Color(0.45f, 0.62f, 1f, 1f), 1.0f, 0.6f, 5.2f, 0.7f);

        // Low-lying mist over water & ruins
        Sprite sprMist = LoadSprite(CustomSpritesDir1 + "/spr_mist.png");
        if (sprMist != null)
        {
            GameObject mistRoot = CreateContainer(mapRoot, "MistOverlay");
            (Vector2 pos, Vector2 scale, float alpha)[] mistSpots =
            {
                (new Vector2(-2.2f, 6.2f), new Vector2(1.1f, 0.8f), 0.24f),
                (new Vector2(0.4f, 1.3f), new Vector2(1.3f, 0.9f), 0.26f),
                (new Vector2(3.8f, -2.6f), new Vector2(1.2f, 0.85f), 0.24f),
                (new Vector2(3.6f, -7.0f), new Vector2(1.1f, 0.8f), 0.25f),
                (new Vector2(-15.5f, 0.2f), new Vector2(1.2f, 0.7f), 0.22f),
                (new Vector2(-11.2f, -6.7f), new Vector2(0.9f, 0.7f), 0.22f),
                (new Vector2(14.8f, 5.0f), new Vector2(1.4f, 1.0f), 0.28f),
                (new Vector2(13.6f, -5.0f), new Vector2(1.4f, 1.0f), 0.28f),
                (new Vector2(-7.8f, -1.8f), new Vector2(1.1f, 0.8f), 0.18f),
                (new Vector2(8.5f, 4.2f), new Vector2(1.1f, 0.8f), 0.20f)
            };

            for (int i = 0; i < mistSpots.Length; i++)
            {
                GameObject mistObj = new GameObject("Mist_" + (i + 1));
                mistObj.transform.SetParent(mistRoot.transform, false);
                mistObj.transform.localPosition = new Vector3(mistSpots[i].pos.x, mistSpots[i].pos.y, 0f);
                mistObj.transform.localScale = new Vector3(mistSpots[i].scale.x, mistSpots[i].scale.y, 1f);
                SpriteRenderer msr = mistObj.AddComponent<SpriteRenderer>();
                msr.sprite = sprMist;
                msr.color = new Color(0.70f, 0.78f, 0.90f, mistSpots[i].alpha);
                msr.sortingLayerName = "Default";
                msr.sortingOrder = 60;
            }
        }
    }

    // =========================================================================
    // MAP 1 BUILDER (Standalone 40x17 Gloomy Forest Map)
    // =========================================================================
    private static SpriteRenderer BuildFinal1Map(SharedSprites sp)
    {
        GameObject mapRoot = new GameObject("Final1Map");

        GameObject groundObj = new GameObject("Final1Ground");
        groundObj.transform.SetParent(mapRoot.transform, false);
        SpriteRenderer groundSr = groundObj.AddComponent<SpriteRenderer>();
        groundSr.sprite = LoadSprite(CustomSpritesDir1 + "/Final1Ground.png");
        groundSr.sortingLayerName = "Default";
        groundSr.sortingOrder = -100;

        // Bridges
        GameObject bridgesRoot = CreateContainer(mapRoot, "Bridges");
        CreateBridge(bridgesRoot, "Bridge_Top", sp.bridgeH, new Vector3(-2.6f, 4.3f, 0f), new Vector3(3.7f, 3.6f, 1f));
        CreateBridge(bridgesRoot, "Bridge_Bottom", sp.bridgeH, new Vector3(4.5f, -5.2f, 0f), new Vector3(3.7f, 3.6f, 1f));

        // Camps (base-aligned capsule/circle colliders matching sprite footprints)
        GameObject campsRoot = CreateContainer(mapRoot, "Camps");
        CreateBaseCapsuleProp(campsRoot, "Camp1_Tent_Left", sp.tent, new Vector3(-17.1f, 5.4f, 0f), new Vector3(0.75f, 0.75f, 1f), 0.70f, 0.40f, 0.08f);
        CreateBaseCapsuleProp(campsRoot, "Camp1_Tent_Right", sp.tent, new Vector3(-12.9f, 5.5f, 0f), new Vector3(0.75f, 0.75f, 1f), 0.70f, 0.40f, 0.08f);
        CreateCampfire(campsRoot, "Camp1_Campfire", sp.campfire, new Vector3(-15.0f, 4.4f, 0f));
        CreateBaseCapsuleProp(campsRoot, "Camp1_Log_Top", sp.log, new Vector3(-15.1f, 5.9f, 0f), new Vector3(0.7f, 0.7f, 1f), 0.74f, 0.38f, 0.12f);
        CreateRotatedBaseCapsuleProp(campsRoot, "Camp1_Log_Left", sp.log, new Vector3(-16.5f, 3.7f, 0f), new Vector3(0.65f, 0.65f, 1f), -35f, 0.74f, 0.38f, 0.12f);
        CreateRotatedBaseCapsuleProp(campsRoot, "Camp1_Log_Right", sp.log, new Vector3(-13.8f, 3.7f, 0f), new Vector3(0.65f, 0.65f, 1f), 35f, 0.74f, 0.38f, 0.12f);
        CreateBaseCircleProp(campsRoot, "Camp1_Signpost", sp.signpost, new Vector3(-6.8f, 3.0f, 0f), new Vector3(0.65f, 0.65f, 1f), 0.22f, 0.06f);

        CreateBaseCapsuleProp(campsRoot, "Camp2_Tent_Top", sp.tent, new Vector3(-14.2f, -2.7f, 0f), new Vector3(0.75f, 0.75f, 1f), 0.70f, 0.40f, 0.08f);
        CreateBaseCapsuleProp(campsRoot, "Camp2_Tent_Right", sp.tent, new Vector3(-12.2f, -3.2f, 0f), new Vector3(0.72f, 0.72f, 1f), 0.70f, 0.40f, 0.08f);
        CreateBaseCapsuleProp(campsRoot, "Camp2_Tent_Bottom", sp.tent, new Vector3(-14.0f, -6.7f, 0f), new Vector3(0.72f, 0.72f, 1f), 0.70f, 0.40f, 0.08f);
        CreateCampfire(campsRoot, "Camp2_Campfire", sp.campfire, new Vector3(-15.9f, -4.7f, 0f));
        CreateRotatedBaseCapsuleProp(campsRoot, "Camp2_Log_Left", sp.log, new Vector3(-17.4f, -4.4f, 0f), new Vector3(0.65f, 0.65f, 1f), 90f, 0.74f, 0.38f, 0.12f);
        CreateRotatedBaseCapsuleProp(campsRoot, "Camp2_Log_Diag", sp.log, new Vector3(-14.4f, -4.1f, 0f), new Vector3(0.65f, 0.65f, 1f), -35f, 0.74f, 0.38f, 0.12f);
        CreateBaseCapsuleProp(campsRoot, "Camp2_Log_Bottom", sp.log, new Vector3(-15.9f, -6.0f, 0f), new Vector3(0.7f, 0.7f, 1f), 0.74f, 0.38f, 0.12f);
        CreateBaseCircleProp(campsRoot, "Camp2_Signpost", sp.signpost, new Vector3(-12.5f, -4.3f, 0f), new Vector3(0.65f, 0.65f, 1f), 0.22f, 0.06f);

        // Fences (smooth continuous rail colliders along fence bases)
        GameObject fencesRoot = CreateContainer(mapRoot, "Fences");
        Vector3 fenceScale = new Vector3(3.8f, 3.8f, 1f);
        BuildHorizontalFence(fencesRoot, "Fence_Camp2_Top", sp.fenceLeftEnd, sp.fenceFront, sp.fenceRightCorner, -16.6f, -1.7f, 10, 0.58f, fenceScale);
        BuildVerticalFence(fencesRoot, "Fence_Camp2_Right", sp.fenceSide, -11.38f, -2.25f, 4, 0.55f, fenceScale);
        BuildHorizontalFence(fencesRoot, "Fence_NorthBridge", sp.fenceLeftEnd, sp.fenceFront, sp.fenceRightEnd, -0.2f, 5.6f, 7, 0.58f, fenceScale);
        BuildHorizontalFence(fencesRoot, "Fence_SERuins_Top", sp.fenceLeftEnd, sp.fenceFront, sp.fenceRightEnd, 11.2f, -2.0f, 7, 0.58f, fenceScale);
        BuildVerticalFence(fencesRoot, "Fence_SERuins_Left", sp.fenceSide, 10.4f, -3.3f, 8, 0.55f, fenceScale);

        // Barrels, Crates & Chests (BreakableLootProp -> drops Gold Coins; base-aligned to sprite bounds; WoodenCart_SE stays indestructible)
        GameObject propsRoot = CreateContainer(mapRoot, "BarrelsAndCrates");
        Vector3 barrelScale = new Vector3(0.55f, 0.55f, 1f);
        Vector3 crateScale = new Vector3(0.58f, 0.58f, 1f);
        Vector3 chestScale = new Vector3(2.8f, 2.8f, 1f);
        GameObject goldCoinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gold Coin.prefab");
        Color woodSplinterColor = new Color(0.58f, 0.36f, 0.18f, 1f);
        Color chestSplinterColor = new Color(0.72f, 0.48f, 0.18f, 1f);

        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "Crate_Camp1_1", sp.crate1, new Vector3(-15.5f, 7.1f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "Crate_Camp1_2", sp.crate2, new Vector3(-14.9f, 7.1f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "Crate_Camp1_3", sp.crate3, new Vector3(-15.2f, 7.6f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseCircleProp(propsRoot, "Barrel_Camp1_1", sp.barrel1, new Vector3(-14.3f, 7.0f, 0f), barrelScale, 0.70f, 0.05f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "Crate_Camp1_East1", sp.crate1, new Vector3(-11.1f, 4.6f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "Crate_Camp1_East2", sp.crate2, new Vector3(-11.1f, 4.0f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "Chest_Camp1", sp.chest, new Vector3(-12.0f, 4.1f, 0f), chestScale, 0.76f, 0.56f, 0.06f, false), goldCoinPrefab, 2, 2, 3, 1, 2, chestSplinterColor);

        AttachBreakableLoot(CreateBaseCircleProp(propsRoot, "Barrel_Camp2_Left", sp.barrel2, new Vector3(-17.0f, -2.0f, 0f), barrelScale, 0.70f, 0.05f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "Crate_MidSouth1", sp.crate1, new Vector3(-4.8f, -3.7f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "Crate_MidSouth2", sp.crate2, new Vector3(-5.5f, -3.7f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseCircleProp(propsRoot, "Barrel_MidSouth", sp.barrel1, new Vector3(-2.8f, -4.1f, 0f), barrelScale, 0.70f, 0.05f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "Chest_RiverBank", sp.smallChest, new Vector3(1.8f, -2.5f, 0f), chestScale, 0.76f, 0.56f, 0.06f, false), goldCoinPrefab, 2, 2, 3, 1, 2, chestSplinterColor);

        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "Crate_EastMid1", sp.crate1, new Vector3(7.4f, 2.7f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "Crate_EastMid2", sp.crate2, new Vector3(8.1f, 2.7f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "Crate_SERuins1", sp.crate1, new Vector3(11.9f, -3.5f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "Crate_SERuins2", sp.crate3, new Vector3(11.9f, -4.2f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        CreateBaseCapsuleProp(propsRoot, "WoodenCart_SE", sp.cart, new Vector3(16.6f, -6.4f, 0f), new Vector3(0.8f, 0.8f, 1f), 0.74f, 0.44f, 0.08f, true);

        // Ruins & Gravestones (base-aligned stone pedestals & fallen columns)
        GameObject ruinsRoot = CreateContainer(mapRoot, "Ruins");
        CreateBaseCapsuleProp(ruinsRoot, "RuinPillar_EastMid1", sp.ruinPillar, new Vector3(9.1f, 4.3f, 0f), new Vector3(0.75f, 0.75f, 1f), 0.44f, 0.22f, 0.05f);
        CreateBaseCapsuleProp(ruinsRoot, "RuinPillar_EastMid2", sp.ruinPillar, new Vector3(10.0f, 4.7f, 0f), new Vector3(0.8f, 0.8f, 1f), 0.44f, 0.22f, 0.05f);
        CreateBaseCircleProp(ruinsRoot, "Signpost_NE", sp.signpost, new Vector3(12.4f, 7.5f, 0f), new Vector3(0.65f, 0.65f, 1f), 0.22f, 0.06f);
        CreateBaseCapsuleProp(ruinsRoot, "RuinFallen_NE1", sp.ruinFallen, new Vector3(13.6f, 5.6f, 0f), new Vector3(0.75f, 0.75f, 1f), 0.72f, 0.36f, 0.14f);
        CreateBaseCapsuleProp(ruinsRoot, "RuinFallen_NE2", sp.ruinFallen, new Vector3(13.4f, 3.6f, 0f), new Vector3(0.75f, 0.75f, 1f), 0.72f, 0.36f, 0.14f);
        CreateBaseCapsuleProp(ruinsRoot, "RuinPillar_NE", sp.ruinPillar, new Vector3(16.2f, 6.1f, 0f), new Vector3(0.7f, 0.7f, 1f), 0.44f, 0.22f, 0.05f);
        CreateBaseCapsuleProp(ruinsRoot, "Gravestone_NE", sp.gravestone, new Vector3(17.7f, 4.4f, 0f), new Vector3(0.8f, 0.8f, 1f), 0.48f, 0.26f, 0.06f);
        CreateBaseCircleProp(ruinsRoot, "StoneRing_NE", sp.campfire, new Vector3(15.6f, 4.5f, 0f), new Vector3(0.65f, 0.65f, 1f), 0.34f, 0.14f);
        CreateBaseCapsuleProp(ruinsRoot, "RuinFallen_SE", sp.ruinFallen, new Vector3(13.6f, -3.5f, 0f), new Vector3(0.85f, 0.85f, 1f), 0.72f, 0.36f, 0.14f);
        CreateBaseCapsuleProp(ruinsRoot, "Gravestone_SE", sp.gravestone, new Vector3(11.9f, -5.8f, 0f), new Vector3(0.75f, 0.75f, 1f), 0.48f, 0.26f, 0.06f);
        CreateBaseCapsuleProp(ruinsRoot, "RuinPillar_SE", sp.ruinPillar, new Vector3(13.0f, -6.5f, 0f), new Vector3(0.75f, 0.75f, 1f), 0.44f, 0.22f, 0.05f);
        CreateBaseCapsuleProp(ruinsRoot, "RuinFallen_MidWest", sp.ruinFallen, new Vector3(-7.6f, -0.7f, 0f), new Vector3(0.7f, 0.7f, 1f), 0.72f, 0.36f, 0.14f);
        CreateBaseCapsuleProp(ruinsRoot, "RuinFallen_SouthMid", sp.ruinFallen, new Vector3(-5.7f, -2.5f, 0f), new Vector3(0.75f, 0.75f, 1f), 0.72f, 0.36f, 0.14f);

        // Rocks (sprite-proportioned base capsules so flat boulders never create tall invisible walls)
        GameObject rocksRoot = CreateContainer(mapRoot, "Rocks");
        Vector3 boulderScale = new Vector3(3.4f, 3.4f, 1f);
        Vector3 smallRockScale = new Vector3(2.8f, 2.8f, 1f);
        Vector2[] boulders = {
            new Vector2(-4.8f, 7.1f), new Vector2(-4.1f, 2.1f), new Vector2(0.4f, -2.9f),
            new Vector2(7.6f, 3.8f), new Vector2(15.2f, 6.2f), new Vector2(17.5f, 6.4f),
            new Vector2(-18.5f, 6.0f), new Vector2(14.5f, -7.2f)
        };
        Sprite[] bSprites = { sp.boulder1, sp.boulder2, sp.boulder3 };
        for (int i = 0; i < boulders.Length; i++)
            CreateBaseCapsuleProp(rocksRoot, "Boulder_" + (i + 1), bSprites[i % bSprites.Length], new Vector3(boulders[i].x, boulders[i].y, 0f), boulderScale, 0.76f, 0.62f, 0.06f);

        Vector2[] smallRocks = {
            new Vector2(-5.8f, 7.9f), new Vector2(-3.2f, 1.5f), new Vector2(1.2f, -3.4f),
            new Vector2(12.2f, -7.1f), new Vector2(15.0f, 3.1f), new Vector2(-9.5f, -1.6f)
        };
        for (int i = 0; i < smallRocks.Length; i++)
            CreateProp(rocksRoot, "SmallRock_" + (i + 1), i % 2 == 0 ? sp.smallRock1 : sp.smallRock2, new Vector3(smallRocks[i].x, smallRocks[i].y, 0f), smallRockScale, false, 0f);

        // Trees & Stumps
        GameObject treesRoot = CreateContainer(mapRoot, "Trees");
        Vector3 treeScale = new Vector3(0.68f, 0.68f, 1f);
        Vector3 autumnScale = new Vector3(0.70f, 0.70f, 1f);

        PlaceTree(treesRoot, "Tree_NW_1", sp.tree1, new Vector2(-19.2f, 7.8f), treeScale);
        PlaceTree(treesRoot, "Tree_NW_2", sp.tree2, new Vector2(-17.4f, 8.0f), treeScale);
        PlaceTree(treesRoot, "Tree_NW_Red1", sp.treeRed, new Vector2(-19.0f, 6.1f), autumnScale);
        PlaceTree(treesRoot, "Tree_NW_Orange1", sp.treeOrange, new Vector2(-17.9f, 3.0f), autumnScale);
        PlaceTree(treesRoot, "Tree_NW_3", sp.tree1, new Vector2(-13.0f, 7.9f), treeScale);
        PlaceTree(treesRoot, "Tree_NW_Red2", sp.treeRed, new Vector2(-10.8f, 7.1f), autumnScale);
        PlaceTree(treesRoot, "Tree_NW_Orange2", sp.treeOrange, new Vector2(-8.7f, 7.1f), autumnScale);
        PlaceTree(treesRoot, "Tree_NW_4", sp.tree1, new Vector2(-7.8f, 5.4f), treeScale);
        PlaceTree(treesRoot, "Tree_NW_5", sp.tree2, new Vector2(-9.7f, 5.1f), treeScale);
        PlaceTree(treesRoot, "Tree_NW_6", sp.tree3, new Vector2(-7.1f, 7.7f), treeScale);

        PlaceTree(treesRoot, "Tree_NE_1", sp.tree1, new Vector2(0.8f, 7.3f), treeScale);
        PlaceTree(treesRoot, "Tree_NE_Orange1", sp.treeOrange, new Vector2(2.3f, 7.6f), autumnScale);
        PlaceTree(treesRoot, "Tree_NE_2", sp.tree2, new Vector2(3.9f, 7.4f), treeScale);
        PlaceTree(treesRoot, "Tree_NE_Orange2", sp.treeOrange, new Vector2(4.9f, 8.0f), autumnScale);
        PlaceTree(treesRoot, "Tree_NE_3", sp.tree3, new Vector2(5.9f, 6.7f), treeScale);
        PlaceTree(treesRoot, "Tree_NE_4", sp.tree1, new Vector2(8.0f, 7.2f), treeScale);
        PlaceTree(treesRoot, "Tree_NE_5", sp.tree2, new Vector2(9.4f, 7.9f), treeScale);
        PlaceTree(treesRoot, "Tree_NE_6", sp.tree2, new Vector2(7.0f, 5.6f), treeScale);

        PlaceTree(treesRoot, "Tree_FarNE_1", sp.tree2, new Vector2(18.0f, 7.8f), treeScale);
        PlaceTree(treesRoot, "Tree_FarNE_2", sp.tree3, new Vector2(19.4f, 6.9f), treeScale);
        PlaceTree(treesRoot, "Tree_FarE_1", sp.tree2, new Vector2(18.6f, 2.2f), treeScale);
        PlaceTree(treesRoot, "Tree_FarE_2", sp.tree3, new Vector2(19.3f, 0.5f), treeScale);
        PlaceTree(treesRoot, "Tree_FarE_Red", sp.treeRed, new Vector2(19.3f, -1.2f), autumnScale);
        PlaceTree(treesRoot, "Tree_FarSE_Red", sp.treeRed, new Vector2(19.4f, -6.9f), autumnScale);
        PlaceTree(treesRoot, "Tree_FarSE_1", sp.tree2, new Vector2(18.2f, -7.8f), treeScale);

        PlaceTree(treesRoot, "Tree_W_1", sp.tree1, new Vector2(-18.4f, -1.3f), treeScale);
        PlaceTree(treesRoot, "Tree_W_2", sp.tree2, new Vector2(-19.5f, -3.2f), treeScale);
        PlaceTree(treesRoot, "Tree_W_3", sp.tree3, new Vector2(-19.4f, -5.6f), treeScale);
        PlaceTree(treesRoot, "Tree_SW_1", sp.tree2, new Vector2(-18.5f, -7.6f), treeScale);
        PlaceTree(treesRoot, "Tree_SW_2", sp.tree1, new Vector2(-16.5f, -7.9f), treeScale);
        PlaceTree(treesRoot, "Tree_SW_3", sp.tree2, new Vector2(-10.1f, -7.9f), treeScale);
        PlaceTree(treesRoot, "Tree_SW_4", sp.tree3, new Vector2(-7.8f, -7.5f), treeScale);
        PlaceTree(treesRoot, "Tree_SW_Orange", sp.treeOrange, new Vector2(-4.8f, -7.8f), autumnScale);
        PlaceTree(treesRoot, "Tree_SW_5", sp.tree1, new Vector2(-3.2f, -7.6f), treeScale);
        PlaceTree(treesRoot, "Tree_SW_Red", sp.treeRed, new Vector2(-6.3f, -8.1f), autumnScale);

        PlaceTree(treesRoot, "Tree_MidW_1", sp.tree2, new Vector2(-10.4f, -0.4f), new Vector3(0.55f, 0.55f, 1f));
        PlaceTree(treesRoot, "Tree_MidW_2", sp.tree3, new Vector2(-9.2f, -0.2f), new Vector3(0.55f, 0.55f, 1f));
        PlaceTree(treesRoot, "Tree_MidE_1", sp.tree1, new Vector2(7.5f, -2.1f), new Vector3(0.55f, 0.55f, 1f));

        Vector2[] stumps = {
            new Vector2(-11.2f, 3.2f), new Vector2(-8.8f, 3.5f), new Vector2(0.4f, -6.9f), new Vector2(17.0f, -2.5f)
        };
        for (int i = 0; i < stumps.Length; i++)
            CreateBaseCircleProp(treesRoot, "TreeStump_" + (i + 1), sp.stump, new Vector3(stumps[i].x, stumps[i].y, 0f), new Vector3(0.75f, 0.75f, 1f), 0.36f, 0.12f);

        // Decorations
        GameObject decoRoot = CreateContainer(mapRoot, "Decorations");
        Vector2[] bushes = {
            new Vector2(-10.5f, 2.5f), new Vector2(-6.3f, 5.5f), new Vector2(-1.4f, 6.2f),
            new Vector2(2.0f, 3.0f), new Vector2(-1.6f, 0.2f), new Vector2(1.9f, -3.7f),
            new Vector2(8.5f, -1.6f), new Vector2(11.3f, 0.2f), new Vector2(16.6f, 3.0f),
            new Vector2(-8.8f, -2.9f), new Vector2(-7.5f, -3.3f), new Vector2(-6.5f, -6.4f)
        };
        for (int i = 0; i < bushes.Length; i++)
            CreateProp(decoRoot, "Bush_" + (i + 1), i % 2 == 0 ? sp.bush : sp.bush1, new Vector3(bushes[i].x, bushes[i].y, 0f), new Vector3(0.72f, 0.72f, 1f), false, 0f);

        Vector2[] ferns = {
            new Vector2(2.2f, 2.3f), new Vector2(-1.8f, 0.0f), new Vector2(11.3f, 0.1f),
            new Vector2(-9.6f, -3.2f), new Vector2(14.5f, 2.2f)
        };
        for (int i = 0; i < ferns.Length; i++)
            CreateProp(decoRoot, "Fern_" + (i + 1), sp.fern, new Vector3(ferns[i].x, ferns[i].y, 0f), new Vector3(0.85f, 0.85f, 1f), false, 0f);

        Vector2[] mushrooms = {
            new Vector2(-1.1f, 6.8f), new Vector2(5.1f, 4.9f), new Vector2(10.0f, 6.3f),
            new Vector2(16.0f, 7.6f), new Vector2(-4.8f, 3.4f), new Vector2(7.6f, -6.7f),
            new Vector2(-18.8f, -4.3f), new Vector2(-1.5f, -7.2f)
        };
        for (int i = 0; i < mushrooms.Length; i++)
            CreateProp(decoRoot, "Mushroom_" + (i + 1), sp.mushroom, new Vector3(mushrooms[i].x, mushrooms[i].y, 0f), new Vector3(0.7f, 0.7f, 1f), false, 0f);

        Vector2[] flowers = {
            new Vector2(-9.2f, 2.6f), new Vector2(-8.4f, -3.0f), new Vector2(-9.5f, -2.5f),
            new Vector2(-9.2f, -6.5f), new Vector2(5.1f, 0.1f), new Vector2(8.8f, 1.3f),
            new Vector2(16.8f, -1.6f), new Vector2(-0.4f, 5.1f), new Vector2(-13.8f, -0.5f)
        };
        for (int i = 0; i < flowers.Length; i++)
            CreateProp(decoRoot, "Flowers_" + (i + 1), sp.flowers, new Vector3(flowers[i].x, flowers[i].y, 0f), new Vector3(0.8f, 0.8f, 1f), false, 0f);

        // --- Animated Flickering Torches & Glowing Firefly ParticleSystem in Gloomy Map 1 ---
        PlaceMap1Torches(mapRoot);
        AddMap1FireflyParticles(mapRoot);

        // Colliders (all 4 outer walls closed for standalone Map 1)
        GameObject collidersObj = CreateContainer(mapRoot, "MapColliders");
        collidersObj.AddComponent<Indestructible>();
        AddBox(collidersObj, new Vector2(0f, 8.9f), new Vector2(42f, 1.0f));
        AddBox(collidersObj, new Vector2(0f, -8.9f), new Vector2(42f, 1.0f));
        AddBox(collidersObj, new Vector2(-20.4f, 0f), new Vector2(1.0f, 18f));
        AddBox(collidersObj, new Vector2(20.4f, 0f), new Vector2(1.0f, 18f));

        // Water Colliders (pixel-accurate polygons fitted to Final1Ground.png with clean openings at Bridge_Top & Bridge_Bottom)
        GameObject waterObj = CreateContainer(mapRoot, "WaterColliders");
        AddPolygon(waterObj, new Vector2[] {
            new Vector2(-4.0f, 8.6f),
            new Vector2(-1.1f, 8.6f),
            new Vector2(-1.35f, 5.25f),
            new Vector2(-4.15f, 5.25f)
        });
        AddPolygon(waterObj, new Vector2[] {
            new Vector2(-3.65f, 3.35f),
            new Vector2(-0.55f, 3.35f),
            new Vector2(1.45f, 2.35f),
            new Vector2(3.35f, 1.45f),
            new Vector2(4.45f, 0.1f),
            new Vector2(5.25f, -1.35f),
            new Vector2(5.85f, -2.95f),
            new Vector2(6.0f, -4.25f),
            new Vector2(3.3f, -4.25f),
            new Vector2(2.85f, -2.9f),
            new Vector2(2.0f, -1.55f),
            new Vector2(0.85f, -0.65f),
            new Vector2(-0.55f, 0.15f),
            new Vector2(-1.85f, 1.15f),
            new Vector2(-3.0f, 2.25f)
        });
        AddPolygon(waterObj, new Vector2[] {
            new Vector2(2.6f, -6.15f),
            new Vector2(5.3f, -6.15f),
            new Vector2(5.05f, -8.6f),
            new Vector2(2.05f, -8.6f)
        });
        AddPolygon(waterObj, new Vector2[] {
            new Vector2(-20.2f, 0.65f),
            new Vector2(-15.5f, 0.55f),
            new Vector2(-13.8f, 0.95f),
            new Vector2(-11.45f, 0.8f),
            new Vector2(-11.35f, 0.1f),
            new Vector2(-12.2f, -0.45f),
            new Vector2(-14.6f, -0.75f),
            new Vector2(-18.5f, -0.8f),
            new Vector2(-20.2f, -0.4f)
        });
        AddPolygon(waterObj, new Vector2[] {
            new Vector2(-12.65f, -6.75f),
            new Vector2(-11.8f, -6.05f),
            new Vector2(-10.5f, -6.1f),
            new Vector2(-9.85f, -6.8f),
            new Vector2(-10.15f, -7.55f),
            new Vector2(-11.4f, -7.75f),
            new Vector2(-12.5f, -7.45f)
        });

        return groundSr;
    }

    // =========================================================================
    // MAP 2 BUILDER (Standalone 40x17 Bright Sunlit Opening Map — map2.jpg)
    // =========================================================================
    private static SpriteRenderer BuildFinal2Map(SharedSprites sp)
    {
        GameObject map2Root = new GameObject("Final2Map");

        GameObject ground2Obj = new GameObject("Final2Ground");
        ground2Obj.transform.SetParent(map2Root.transform, false);
        SpriteRenderer ground2Sr = ground2Obj.AddComponent<SpriteRenderer>();
        ground2Sr.sprite = LoadSprite(CustomSpritesDir2 + "/Final2Ground.png");
        ground2Sr.sortingLayerName = "Default";
        ground2Sr.sortingOrder = -100;

        // Diagonal Bridge
        GameObject bridgesRoot = CreateContainer(map2Root, "Bridges");
        CreateBridge(bridgesRoot, "Bridge_Diagonal", sp.bridgeDiag, new Vector3(2.2f, -1.2f, 0f), new Vector3(1.05f, 1.05f, 1f));

        // Camps (base-aligned capsule/circle colliders matching sprite footprints)
        GameObject campsRoot = CreateContainer(map2Root, "Camps");
        CreateBaseCapsuleProp(campsRoot, "M2_NW_Tent1", sp.tent, new Vector3(-16.4f, 6.2f, 0f), new Vector3(0.76f, 0.76f, 1f), 0.70f, 0.40f, 0.08f);
        CreateBaseCapsuleProp(campsRoot, "M2_NW_Tent2", sp.tent, new Vector3(-13.4f, 6.2f, 0f), new Vector3(0.68f, 0.68f, 1f), 0.70f, 0.40f, 0.08f);
        CreateBaseCapsuleProp(campsRoot, "M2_NW_Tent3", sp.tent, new Vector3(-11.2f, 6.1f, 0f), new Vector3(0.76f, 0.76f, 1f), 0.70f, 0.40f, 0.08f);
        CreateBaseCircleProp(campsRoot, "M2_NW_Campfire", sp.campfire, new Vector3(-13.3f, 4.7f, 0f), new Vector3(0.78f, 0.78f, 1f), 0.34f, 0.14f);
        CreateRotatedBaseCapsuleProp(campsRoot, "M2_NW_LogLeft", sp.log, new Vector3(-14.7f, 5.2f, 0f), new Vector3(0.66f, 0.66f, 1f), 28f, 0.74f, 0.38f, 0.12f);
        CreateRotatedBaseCapsuleProp(campsRoot, "M2_NW_LogRight", sp.log, new Vector3(-11.9f, 5.1f, 0f), new Vector3(0.66f, 0.66f, 1f), -28f, 0.74f, 0.38f, 0.12f);
        CreateBaseCapsuleProp(campsRoot, "M2_NW_Cart", sp.cart, new Vector3(-16.9f, 4.1f, 0f), new Vector3(0.82f, 0.82f, 1f), 0.74f, 0.44f, 0.08f);
        CreateBaseCircleProp(campsRoot, "M2_NW_Signpost", sp.signpost, new Vector3(-8.5f, 2.7f, 0f), new Vector3(0.65f, 0.65f, 1f), 0.22f, 0.06f);

        CreateBaseCapsuleProp(campsRoot, "M2_SW_Tent1", sp.tent, new Vector3(-16.8f, -2.1f, 0f), new Vector3(0.76f, 0.76f, 1f), 0.70f, 0.40f, 0.08f);
        CreateBaseCapsuleProp(campsRoot, "M2_SW_Tent2", sp.tent, new Vector3(-14.6f, -2.0f, 0f), new Vector3(0.76f, 0.76f, 1f), 0.70f, 0.40f, 0.08f);
        CreateBaseCapsuleProp(campsRoot, "M2_SW_Tent3", sp.tent, new Vector3(-17.3f, -5.8f, 0f), new Vector3(0.74f, 0.74f, 1f), 0.70f, 0.40f, 0.08f);
        CreateBaseCapsuleProp(campsRoot, "M2_SW_Tent4", sp.tent, new Vector3(-14.8f, -5.3f, 0f), new Vector3(0.74f, 0.74f, 1f), 0.70f, 0.40f, 0.08f);
        CreateBaseCircleProp(campsRoot, "M2_SW_Signpost", sp.signpost, new Vector3(-8.0f, -1.5f, 0f), new Vector3(0.65f, 0.65f, 1f), 0.22f, 0.06f);

        CreateBaseCapsuleProp(campsRoot, "M2_SE_Tent", sp.tent, new Vector3(16.8f, -1.8f, 0f), new Vector3(0.78f, 0.78f, 1f), 0.70f, 0.40f, 0.08f);
        CreateBaseCircleProp(campsRoot, "M2_SE_Campfire", sp.campfire, new Vector3(15.2f, -3.5f, 0f), new Vector3(0.8f, 0.8f, 1f), 0.34f, 0.14f);
        CreateBaseCapsuleProp(campsRoot, "M2_SE_LogTop", sp.log, new Vector3(15.1f, -2.3f, 0f), new Vector3(0.68f, 0.68f, 1f), 0.74f, 0.38f, 0.12f);
        CreateRotatedBaseCapsuleProp(campsRoot, "M2_SE_LogLeft", sp.log, new Vector3(13.7f, -4.1f, 0f), new Vector3(0.68f, 0.68f, 1f), -58f, 0.74f, 0.38f, 0.12f);
        CreateRotatedBaseCapsuleProp(campsRoot, "M2_SE_LogRight", sp.log, new Vector3(16.8f, -4.1f, 0f), new Vector3(0.68f, 0.68f, 1f), 58f, 0.74f, 0.38f, 0.12f);

        // Fences (smooth continuous rail colliders along fence bases)
        GameObject fencesRoot = CreateContainer(map2Root, "Fences");
        Vector3 fenceScale = new Vector3(3.8f, 3.8f, 1f);
        BuildVerticalFence(fencesRoot, "M2_Fence_SWCamp", sp.fenceSide, -10.5f, -1.0f, 5, 0.56f, fenceScale);
        BuildVerticalFence(fencesRoot, "M2_Fence_SouthRuins", sp.fenceSide, 8.0f, -4.7f, 7, 0.56f, fenceScale);
        BuildDiagonalFence(fencesRoot, "M2_Fence_NERiver", sp.fenceFront, new Vector2(9.6f, 2.3f), new Vector2(0.56f, 0.36f), 6, fenceScale);

        // Barrels, Crates & Chests (BreakableLootProp -> drops Gold Coins; base-aligned to sprite bounds)
        GameObject propsRoot = CreateContainer(map2Root, "BarrelsAndCrates");
        Vector3 barrelScale = new Vector3(0.55f, 0.55f, 1f);
        Vector3 crateScale = new Vector3(0.58f, 0.58f, 1f);
        Vector3 chestScale = new Vector3(2.8f, 2.8f, 1f);
        GameObject goldCoinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gold Coin.prefab");
        Color woodSplinterColor = new Color(0.58f, 0.36f, 0.18f, 1f);
        Color chestSplinterColor = new Color(0.72f, 0.48f, 0.18f, 1f);

        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "M2_NW_Crate1", sp.crate1, new Vector3(-12.2f, 6.8f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "M2_NW_Crate2", sp.crate2, new Vector3(-11.6f, 6.8f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseCircleProp(propsRoot, "M2_NW_Barrel", sp.barrel1, new Vector3(-10.3f, 5.2f, 0f), barrelScale, 0.70f, 0.05f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "M2_SW_Crate1", sp.crate1, new Vector3(-13.4f, -2.3f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "M2_SW_Crate2", sp.crate3, new Vector3(-18.5f, -3.1f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "M2_SW_Chest", sp.chest, new Vector3(-12.5f, -5.7f, 0f), chestScale, 0.76f, 0.56f, 0.06f, false), goldCoinPrefab, 2, 2, 3, 1, 2, chestSplinterColor);
        AttachBreakableLoot(CreateBaseCircleProp(propsRoot, "M2_SW_Barrel", sp.barrel2, new Vector3(-12.0f, -5.0f, 0f), barrelScale, 0.70f, 0.05f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "M2_SE_Crate1", sp.crate1, new Vector3(14.3f, -1.4f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "M2_SE_Crate2", sp.crate2, new Vector3(15.0f, -1.4f, 0f), crateScale, 0.76f, 0.62f, 0.06f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseCircleProp(propsRoot, "M2_SE_Barrel1", sp.barrel1, new Vector3(15.7f, -1.3f, 0f), barrelScale, 0.70f, 0.05f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseCircleProp(propsRoot, "M2_SE_Barrel2", sp.barrel2, new Vector3(18.0f, -2.3f, 0f), barrelScale, 0.70f, 0.05f, false), goldCoinPrefab, 1, 1, 1, 1, 2, woodSplinterColor);
        AttachBreakableLoot(CreateBaseBoxProp(propsRoot, "M2_SE_Chest", sp.smallChest, new Vector3(17.5f, -5.2f, 0f), chestScale, 0.76f, 0.56f, 0.06f, false), goldCoinPrefab, 2, 2, 3, 1, 2, chestSplinterColor);

        // Ruins & Graveyard (base-aligned stone pedestals & fallen columns)
        GameObject ruinsRoot = CreateContainer(map2Root, "Ruins");
        CreateBaseCapsuleProp(ruinsRoot, "M2_TallPillar_1", sp.tallPillar, new Vector3(3.3f, -4.3f, 0f), new Vector3(0.85f, 0.85f, 1f), 0.44f, 0.22f, 0.05f);
        CreateBaseCapsuleProp(ruinsRoot, "M2_TallPillar_2", sp.tallPillar, new Vector3(2.3f, -7.2f, 0f), new Vector3(0.8f, 0.8f, 1f), 0.44f, 0.22f, 0.05f);
        CreateBaseCapsuleProp(ruinsRoot, "M2_RuinPillar_1", sp.ruinPillar, new Vector3(4.1f, -5.5f, 0f), new Vector3(0.75f, 0.75f, 1f), 0.44f, 0.22f, 0.05f);
        CreateBaseCapsuleProp(ruinsRoot, "M2_RuinPillar_2", sp.ruinPillar, new Vector3(6.9f, -6.4f, 0f), new Vector3(0.78f, 0.78f, 1f), 0.44f, 0.22f, 0.05f);
        CreateRotatedBaseCapsuleProp(ruinsRoot, "M2_RuinFallen_1", sp.ruinFallen, new Vector3(-0.6f, -5.4f, 0f), new Vector3(0.78f, 0.78f, 1f), 32f, 0.72f, 0.36f, 0.14f);
        CreateRotatedBaseCapsuleProp(ruinsRoot, "M2_RuinFallen_2", sp.ruinFallen, new Vector3(1.0f, -5.3f, 0f), new Vector3(0.72f, 0.72f, 1f), 40f, 0.72f, 0.36f, 0.14f);
        CreateBaseCapsuleProp(ruinsRoot, "M2_RuinFallen_3", sp.ruinFallen, new Vector3(5.3f, -5.3f, 0f), new Vector3(0.76f, 0.76f, 1f), 0.72f, 0.36f, 0.14f);
        CreateBaseCapsuleProp(ruinsRoot, "M2_RuinFallen_4", sp.ruinFallen, new Vector3(5.0f, -7.2f, 0f), new Vector3(0.7f, 0.7f, 1f), 0.72f, 0.36f, 0.14f);

        CreateBaseCapsuleProp(ruinsRoot, "M2_LakePillar", sp.ruinPillar, new Vector3(8.5f, 0.7f, 0f), new Vector3(0.82f, 0.82f, 1f), 0.44f, 0.22f, 0.05f);
        CreateBaseCapsuleProp(ruinsRoot, "M2_LakeFallen", sp.ruinFallen, new Vector3(8.6f, -0.8f, 0f), new Vector3(0.8f, 0.8f, 1f), 0.72f, 0.36f, 0.14f);
        CreateBaseCapsuleProp(ruinsRoot, "M2_LakeStone", sp.gravestone, new Vector3(6.9f, -1.2f, 0f), new Vector3(0.75f, 0.75f, 1f), 0.48f, 0.26f, 0.06f);

        CreateBaseCapsuleProp(ruinsRoot, "M2_Grave_1", sp.gravestone, new Vector3(14.8f, 6.7f, 0f), new Vector3(0.8f, 0.8f, 1f), 0.48f, 0.26f, 0.06f);
        CreateBaseCapsuleProp(ruinsRoot, "M2_Grave_2", sp.gravestone, new Vector3(16.2f, 6.8f, 0f), new Vector3(0.78f, 0.78f, 1f), 0.48f, 0.26f, 0.06f);
        CreateBaseCapsuleProp(ruinsRoot, "M2_Grave_3", sp.gravestone, new Vector3(17.7f, 6.5f, 0f), new Vector3(0.82f, 0.82f, 1f), 0.48f, 0.26f, 0.06f);
        CreateBaseCapsuleProp(ruinsRoot, "M2_Grave_4", sp.gravestone, new Vector3(18.5f, 5.1f, 0f), new Vector3(0.76f, 0.76f, 1f), 0.48f, 0.26f, 0.06f);
        CreateBaseCapsuleProp(ruinsRoot, "M2_NE_Fallen", sp.ruinFallen, new Vector3(18.2f, 2.2f, 0f), new Vector3(0.72f, 0.72f, 1f), 0.72f, 0.36f, 0.14f);

        // Rocks (sprite-proportioned base capsules)
        GameObject rocksRoot = CreateContainer(map2Root, "Rocks");
        Vector3 boulderScale = new Vector3(3.4f, 3.4f, 1f);
        Vector3 smallRockScale = new Vector3(2.8f, 2.8f, 1f);
        Vector2[] boulders = {
            new Vector2(-10.4f, 7.6f), new Vector2(-5.5f, -2.5f), new Vector2(9.7f, 0.0f),
            new Vector2(15.8f, -7.0f), new Vector2(2.0f, 4.7f), new Vector2(14.0f, 5.6f)
        };
        Sprite[] bSprites = { sp.boulder1, sp.boulder2, sp.boulder3 };
        for (int i = 0; i < boulders.Length; i++)
            CreateBaseCapsuleProp(rocksRoot, "M2_Boulder_" + (i + 1), bSprites[i % bSprites.Length], new Vector3(boulders[i].x, boulders[i].y, 0f), boulderScale, 0.76f, 0.62f, 0.06f);

        Vector2[] smallRocks = {
            new Vector2(0.8f, -6.6f), new Vector2(3.8f, -6.9f), new Vector2(6.5f, -4.6f),
            new Vector2(13.6f, 5.0f), new Vector2(-4.5f, -2.9f)
        };
        for (int i = 0; i < smallRocks.Length; i++)
            CreateProp(rocksRoot, "M2_SmallRock_" + (i + 1), i % 2 == 0 ? sp.smallRock1 : sp.smallRock2, new Vector3(smallRocks[i].x, smallRocks[i].y, 0f), smallRockScale, false, 0f);

        // Trees, Fallen Trunks & Stumps
        GameObject treesRoot = CreateContainer(map2Root, "Trees");
        Vector3 treeScale = new Vector3(0.68f, 0.68f, 1f);
        Vector3 autumnScale = new Vector3(0.70f, 0.70f, 1f);

        PlaceTree(treesRoot, "M2_Tree_NW1", sp.tree1, new Vector2(-19.0f, 7.2f), treeScale);
        PlaceTree(treesRoot, "M2_Tree_NW_Red", sp.treeRed, new Vector2(-17.0f, 8.0f), autumnScale);
        PlaceTree(treesRoot, "M2_Tree_NW_Yel", sp.treeYellow, new Vector2(-14.0f, 7.9f), autumnScale);
        PlaceTree(treesRoot, "M2_Tree_W_Orange", sp.treeOrange, new Vector2(-19.4f, 4.6f), autumnScale);
        PlaceTree(treesRoot, "M2_Tree_W_Yel1", sp.treeYellow, new Vector2(-17.2f, 0.8f), autumnScale);
        PlaceTree(treesRoot, "M2_Tree_W_Pine", sp.tree3, new Vector2(-15.2f, 1.3f), treeScale);
        PlaceTree(treesRoot, "M2_Tree_W_Oak", sp.tree1, new Vector2(-13.0f, 0.7f), treeScale);
        PlaceTree(treesRoot, "M2_Tree_W_Yel2", sp.treeYellow, new Vector2(-19.4f, -1.2f), autumnScale);
        PlaceTree(treesRoot, "M2_Tree_SW_Yel", sp.treeYellow, new Vector2(-15.0f, -7.8f), autumnScale);
        PlaceTree(treesRoot, "M2_Tree_SW_Green", sp.tree2, new Vector2(-13.5f, -7.3f), treeScale);

        PlaceTree(treesRoot, "M2_Hill_Red1", sp.treeRed, new Vector2(-5.7f, 7.9f), autumnScale);
        PlaceTree(treesRoot, "M2_Hill_Oak1", sp.tree1, new Vector2(-4.7f, 5.7f), new Vector3(0.78f, 0.78f, 1f));
        PlaceTree(treesRoot, "M2_Hill_Yel1", sp.treeYellow, new Vector2(-1.8f, 6.7f), new Vector3(0.76f, 0.76f, 1f));
        PlaceTree(treesRoot, "M2_Hill_Pine1", sp.tree3, new Vector2(0.4f, 7.1f), treeScale);
        PlaceTree(treesRoot, "M2_Hill_Yel2", sp.treeYellow, new Vector2(2.3f, 7.7f), autumnScale);
        PlaceTree(treesRoot, "M2_Hill_Green1", sp.tree2, new Vector2(-3.2f, 3.6f), treeScale);
        PlaceTree(treesRoot, "M2_Hill_Orange1", sp.treeOrange, new Vector2(-1.4f, 4.2f), autumnScale);
        PlaceTree(treesRoot, "M2_Hill_Green2", sp.tree1, new Vector2(5.4f, 7.4f), treeScale);
        PlaceTree(treesRoot, "M2_Hill_Pine2", sp.tree3, new Vector2(7.6f, 7.8f), treeScale);

        PlaceTree(treesRoot, "M2_S_Yel", sp.treeYellow, new Vector2(-5.2f, -7.1f), autumnScale);
        PlaceTree(treesRoot, "M2_S_Orange", sp.treeOrange, new Vector2(-3.6f, -7.9f), autumnScale);
        PlaceTree(treesRoot, "M2_S_Pine", sp.tree3, new Vector2(-2.1f, -7.6f), treeScale);
        PlaceTree(treesRoot, "M2_E_Pine1", sp.tree3, new Vector2(13.6f, 0.3f), treeScale);
        PlaceTree(treesRoot, "M2_E_Yel1", sp.treeYellow, new Vector2(15.0f, 0.6f), autumnScale);
        PlaceTree(treesRoot, "M2_E_Oak", sp.tree1, new Vector2(11.4f, -4.4f), treeScale);
        PlaceTree(treesRoot, "M2_E_Pine2", sp.tree3, new Vector2(19.0f, 0.2f), treeScale);
        PlaceTree(treesRoot, "M2_SE_Yel", sp.treeYellow, new Vector2(19.4f, -4.3f), autumnScale);
        PlaceTree(treesRoot, "M2_SE_Red", sp.treeRed, new Vector2(18.6f, -7.5f), autumnScale);
        PlaceTree(treesRoot, "M2_NE_Pine", sp.tree3, new Vector2(18.9f, 7.8f), treeScale);

        CreateBaseCapsuleProp(treesRoot, "M2_FallenTrunk_SW", sp.fallenTrunk, new Vector3(-12.8f, -0.8f, 0f), new Vector3(0.82f, 0.82f, 1f), 0.72f, 0.36f, 0.14f);
        CreateRotatedBaseCapsuleProp(treesRoot, "M2_FallenTrunk_Hill", sp.fallenTrunk, new Vector3(0.6f, 4.1f, 0f), new Vector3(0.75f, 0.75f, 1f), 32f, 0.72f, 0.36f, 0.14f);
        CreateRotatedBaseCapsuleProp(treesRoot, "M2_FallenTrunk_SE", sp.fallenTrunk, new Vector3(13.0f, -7.1f, 0f), new Vector3(0.8f, 0.8f, 1f), -18f, 0.72f, 0.36f, 0.14f);
        CreateBaseCircleProp(treesRoot, "M2_Stump_Center", sp.stump, new Vector3(-5.2f, -1.0f, 0f), new Vector3(0.76f, 0.76f, 1f), 0.36f, 0.12f);
        CreateBaseCircleProp(treesRoot, "M2_Stump_Hill", sp.stump, new Vector3(0.7f, 2.2f, 0f), new Vector3(0.78f, 0.78f, 1f), 0.36f, 0.12f);

        // Decorations
        GameObject decoRoot = CreateContainer(map2Root, "Decorations");
        Vector2[] bushes = {
            new Vector2(-7.8f, 0.8f), new Vector2(-1.2f, -1.2f), new Vector2(5.6f, -1.3f),
            new Vector2(12.2f, -5.6f), new Vector2(16.6f, 1.5f), new Vector2(-10.8f, -6.3f)
        };
        for (int i = 0; i < bushes.Length; i++)
            CreateProp(decoRoot, "M2_Bush_" + (i + 1), i % 2 == 0 ? sp.bush : sp.bush1, new Vector3(bushes[i].x, bushes[i].y, 0f), new Vector3(0.72f, 0.72f, 1f), false, 0f);

        Vector2[] flowers = {
            new Vector2(-7.2f, 1.2f), new Vector2(5.4f, -1.1f), new Vector2(-10.8f, -6.6f),
            new Vector2(11.6f, -6.5f), new Vector2(2.6f, -2.9f), new Vector2(-11.4f, -0.2f),
            new Vector2(5.6f, 4.4f), new Vector2(13.5f, 3.8f)
        };
        for (int i = 0; i < flowers.Length; i++)
            CreateProp(decoRoot, "M2_Flowers_" + (i + 1), sp.flowers, new Vector3(flowers[i].x, flowers[i].y, 0f), new Vector3(0.82f, 0.82f, 1f), false, 0f);

        Vector2[] mushrooms = {
            new Vector2(-16.5f, 2.2f), new Vector2(-6.2f, -0.7f), new Vector2(11.2f, -7.4f),
            new Vector2(7.6f, 1.5f), new Vector2(-12.5f, -3.1f)
        };
        for (int i = 0; i < mushrooms.Length; i++)
            CreateProp(decoRoot, "M2_Mushroom_" + (i + 1), sp.mushroom, new Vector3(mushrooms[i].x, mushrooms[i].y, 0f), new Vector3(0.7f, 0.7f, 1f), false, 0f);

        Vector2[] ferns = {
            new Vector2(-6.5f, -2.6f), new Vector2(0.8f, 1.8f), new Vector2(14.0f, -6.4f), new Vector2(-10.2f, 1.5f)
        };
        for (int i = 0; i < ferns.Length; i++)
            CreateProp(decoRoot, "M2_Fern_" + (i + 1), sp.fern, new Vector3(ferns[i].x, ferns[i].y, 0f), new Vector3(0.85f, 0.85f, 1f), false, 0f);

        // Colliders (all 4 outer walls + continuous Northern Cliff Terrace polygon fitted to Final2Ground.png)
        GameObject collidersObj = CreateContainer(map2Root, "MapColliders");
        collidersObj.AddComponent<Indestructible>();
        AddBox(collidersObj, new Vector2(0f, 8.9f), new Vector2(42f, 1.0f));
        AddBox(collidersObj, new Vector2(0f, -8.9f), new Vector2(42f, 1.0f));
        AddBox(collidersObj, new Vector2(-20.4f, 0f), new Vector2(1.0f, 18f));
        AddBox(collidersObj, new Vector2(20.4f, 0f), new Vector2(1.0f, 18f));
        AddPolygon(collidersObj, new Vector2[] {
            new Vector2(-8.4f, 8.6f),
            new Vector2(9.6f, 8.6f),
            new Vector2(8.2f, 6.4f),
            new Vector2(7.3f, 5.2f),
            new Vector2(2.0f, 5.1f),
            new Vector2(0.6f, 3.9f),
            new Vector2(-0.6f, 2.8f),
            new Vector2(-1.8f, 1.7f),
            new Vector2(-5.0f, 1.5f),
            new Vector2(-7.1f, 1.9f),
            new Vector2(-7.4f, 3.8f),
            new Vector2(-8.0f, 6.2f)
        });

        // Water Colliders (pixel-accurate polygons for NE river + lake and SW river, leaving Bridge_Diagonal completely clear)
        GameObject waterObj = CreateContainer(map2Root, "WaterColliders");
        AddPolygon(waterObj, new Vector2[] {
            new Vector2(12.2f, 8.6f),
            new Vector2(16.4f, 8.6f),
            new Vector2(14.5f, 7.2f),
            new Vector2(12.4f, 5.8f),
            new Vector2(10.7f, 4.4f),
            new Vector2(8.7f, 3.0f),
            new Vector2(7.4f, 1.5f),
            new Vector2(6.8f, 0.0f),
            new Vector2(5.4f, -0.5f),
            new Vector2(3.8f, 0.25f),
            new Vector2(1.4f, 0.35f),
            new Vector2(1.1f, 2.2f),
            new Vector2(1.4f, 3.3f),
            new Vector2(3.8f, 3.9f),
            new Vector2(6.5f, 4.1f),
            new Vector2(8.6f, 5.3f),
            new Vector2(10.5f, 6.7f)
        });
        AddPolygon(waterObj, new Vector2[] {
            new Vector2(-1.5f, -2.1f),
            new Vector2(0.45f, -2.55f),
            new Vector2(-0.1f, -3.65f),
            new Vector2(-1.6f, -4.65f),
            new Vector2(-4.2f, -5.4f),
            new Vector2(-5.5f, -6.2f),
            new Vector2(-7.5f, -7.6f),
            new Vector2(-8.4f, -8.6f),
            new Vector2(-12.0f, -8.6f),
            new Vector2(-10.8f, -7.4f),
            new Vector2(-8.8f, -5.9f),
            new Vector2(-6.7f, -4.4f),
            new Vector2(-4.1f, -3.0f)
        });

        // --- Enchanted Forest Sunbeams & Falling Leaves ParticleSystem (Leaf_Particle.png) on Bright Map 2 ---
        AddMap2SunbeamsAndFallingLeaves(map2Root);

        return ground2Sr;
    }

    private static void AddMap1FireflyParticles(GameObject map1Root)
    {
        Sprite particleSprite = LoadSprite("Assets/Sprites/Vegetation/Particle Sprite.png");
        if (particleSprite == null) return;

        // Dedicated HDR Glowshade material so fireflies glow softly with URP Bloom in gloomy Map 1
        string matPath = CustomSpritesDir1 + "/FireflyGlow_Map1.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        Shader glowShader = Shader.Find("Custom/Glowshade");
        if (glowShader == null) glowShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (mat == null && glowShader != null)
        {
            mat = new Material(glowShader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        if (mat != null)
        {
            if (glowShader != null) mat.shader = glowShader;
            mat.SetColor("_Color", new Color(1.75f, 2.55f, 1.05f, 1f)); // Warm glowing firefly emerald-gold HDR!
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
        }

        GameObject psObj = new GameObject("FireflyParticles");
        psObj.transform.SetParent(map1Root.transform, false);
        psObj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 10f;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.28f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.85f, 1.0f, 0.65f, 0.95f),
            new Color(0.65f, 0.96f, 1.0f, 0.95f));
        main.maxParticles = 75;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 11f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(37f, 15f, 0.1f);

        var tsa = ps.textureSheetAnimation;
        tsa.enabled = true;
        tsa.mode = ParticleSystemAnimationMode.Sprites;
        tsa.AddSprite(particleSprite);

        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.22f), new GradientAlphaKey(0.85f, 0.72f), new GradientAlphaKey(0f, 1f) }
        );
        colLife.color = new ParticleSystem.MinMaxGradient(g);

        var sizeLife = ps.sizeOverLifetime;
        sizeLife.enabled = true;
        AnimationCurve twinkle = new AnimationCurve(
            new Keyframe(0f, 0.35f),
            new Keyframe(0.25f, 1.05f),
            new Keyframe(0.50f, 0.65f),
            new Keyframe(0.75f, 1.0f),
            new Keyframe(1f, 0.25f)
        );
        sizeLife.size = new ParticleSystem.MinMaxCurve(1f, twinkle);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.55f;
        noise.frequency = 0.35f;
        noise.scrollSpeed = 0.22f;
        noise.separateAxes = false;

        var psr = psObj.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Billboard;
        psr.sortingLayerName = "Default";
        psr.sortingOrder = 65;
        if (mat != null) psr.sharedMaterial = mat;
    }

    private static void AddMap2SunbeamsAndFallingLeaves(GameObject map2Root)
    {
        Material unlitMat = AssetDatabase.LoadAssetAtPath<Material>(CustomSpritesDir2 + "/PortalUnlit.mat");
        if (unlitMat == null)
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (unlitShader != null)
            {
                unlitMat = new Material(unlitShader);
                AssetDatabase.CreateAsset(unlitMat, CustomSpritesDir2 + "/PortalUnlit.mat");
                AssetDatabase.SaveAssets();
            }
        }

        // Soft diagonal golden sunlight shafts
        Sprite sprBeam = LoadSprite(CustomSpritesDir2 + "/spr_sunbeam.png");
        if (sprBeam != null)
        {
            GameObject beamsRoot = CreateContainer(map2Root, "Sunbeams");
            (Vector2 pos, float angle, Vector2 scale)[] beams =
            {
                (new Vector2(-12.5f, 4.2f), 28f, new Vector2(1.4f, 1.3f)),
                (new Vector2(-3.0f, 3.6f), 26f, new Vector2(1.5f, 1.4f)),
                (new Vector2(6.5f, 4.0f), 28f, new Vector2(1.4f, 1.35f)),
                (new Vector2(14.5f, 3.8f), 30f, new Vector2(1.35f, 1.3f)),
                (new Vector2(-7.0f, -3.5f), 27f, new Vector2(1.25f, 1.15f))
            };
            for (int i = 0; i < beams.Length; i++)
            {
                GameObject bObj = new GameObject("Sunbeam_" + (i + 1));
                bObj.transform.SetParent(beamsRoot.transform, false);
                bObj.transform.localPosition = new Vector3(beams[i].pos.x, beams[i].pos.y, 0f);
                bObj.transform.localRotation = Quaternion.Euler(0f, 0f, -beams[i].angle);
                bObj.transform.localScale = new Vector3(beams[i].scale.x, beams[i].scale.y, 1f);
                SpriteRenderer sr = bObj.AddComponent<SpriteRenderer>();
                sr.sprite = sprBeam;
                sr.color = new Color(1f, 0.98f, 0.72f, 0.45f);
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 55;
                if (unlitMat != null) sr.sharedMaterial = unlitMat;
            }
        }

        // Gently fluttering Falling Leaves ParticleSystem using Assets/Sprites/Vegetation/Leaf_Particle.png
        Sprite leafSprite = LoadSprite("Assets/Sprites/Vegetation/Leaf_Particle.png");
        if (leafSprite != null)
        {
            GameObject leafObj = new GameObject("FallingLeaves");
            leafObj.transform.SetParent(map2Root.transform, false);
            leafObj.transform.localPosition = new Vector3(1.5f, 2.5f, 0f);

            ParticleSystem ps = leafObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 12f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6.0f, 9.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.85f, 1.0f, 0.72f, 0.95f),
                new Color(1.0f, 0.92f, 0.48f, 0.95f)); // Soft green & golden autumn leaves!
            main.maxParticles = 65;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 8f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(38f, 14f, 0.1f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.85f, -0.35f);
            vel.y = new ParticleSystem.MinMaxCurve(-1.05f, -0.55f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.45f;
            noise.frequency = 0.4f;
            noise.scrollSpeed = 0.18f;

            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.mode = ParticleSystemAnimationMode.Sprites;
            tsa.AddSprite(leafSprite);

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            Gradient lg = new Gradient();
            lg.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.15f), new GradientAlphaKey(0.9f, 0.78f), new GradientAlphaKey(0f, 1f) }
            );
            colLife.color = new ParticleSystem.MinMaxGradient(lg);

            var psr = leafObj.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.sortingLayerName = "Default";
            psr.sortingOrder = 62;
            if (unlitMat != null) psr.sharedMaterial = unlitMat;
        }
    }

    // =========================================================================
    // LOW-LEVEL SPRITE / PROP / MENU HELPERS
    // =========================================================================
    private struct SharedSprites
    {
        public Sprite tree1, tree2, tree3, bush, bush1;
        public Sprite barrel1, barrel2, crate1, crate2, crate3, chest, smallChest;
        public Sprite bridgeH, bridgeDiag;
        public Sprite boulder1, boulder2, boulder3, smallRock1, smallRock2;
        public Sprite fenceFront, fenceSide, fenceLeftEnd, fenceRightEnd, fenceRightCorner;
        public Sprite tent, campfire, log, stump, signpost, cart;
        public Sprite treeRed, treeOrange, treeYellow, fallenTrunk, tallPillar;
        public Sprite ruinPillar, ruinFallen, gravestone, mushroom, flowers, fern;
    }

    private static SharedSprites LoadSharedSprites()
    {
        return new SharedSprites
        {
            tree1 = LoadSprite("Assets/Sprites/Vegetation/spr_tree1.png"),
            tree2 = LoadSprite("Assets/Sprites/Vegetation/spr_tree2.png"),
            tree3 = LoadSprite("Assets/Sprites/Vegetation/spr_tree3.png"),
            bush = LoadSprite("Assets/Sprites/Vegetation/Bush.png"),
            bush1 = LoadSprite("Assets/Sprites/Vegetation/Bush1.png"),
            barrel1 = LoadSprite("Assets/Sprites/Objects and buildings/Barrels and crates/spr_barrel1.png"),
            barrel2 = LoadSprite("Assets/Sprites/Objects and buildings/Barrels and crates/spr_barrel2.png"),
            crate1 = LoadSprite("Assets/Sprites/Objects and buildings/Barrels and crates/spr_crate1.png"),
            crate2 = LoadSprite("Assets/Sprites/Objects and buildings/Barrels and crates/spr_crate2.png"),
            crate3 = LoadSprite("Assets/Sprites/Objects and buildings/Barrels and crates/spr_crate3.png"),
            chest = LoadSprite("Assets/Sprites/Objects and buildings/Chest/spr_chest.png"),
            smallChest = LoadSprite("Assets/Sprites/Objects and buildings/Chest/spr_small_chest.png"),
            bridgeH = LoadSprite("Assets/Sprites/Objects and buildings/Bridge/spr_wooden_bridge_horizontal.png"),
            bridgeDiag = LoadSprite(CustomSpritesDir2 + "/spr_wooden_bridge_diagonal.png"),
            boulder1 = LoadSprite("Assets/Sprites/Rocks/spr_boulder1.png"),
            boulder2 = LoadSprite("Assets/Sprites/Rocks/spr_boulder2.png"),
            boulder3 = LoadSprite("Assets/Sprites/Rocks/spr_boulder3.png"),
            smallRock1 = LoadSprite("Assets/Sprites/Rocks/spr_smallrock1.png"),
            smallRock2 = LoadSprite("Assets/Sprites/Rocks/spr_smallrock2.png"),
            fenceFront = LoadSprite("Assets/Sprites/Objects and buildings/Fences/spr_front_fence.png"),
            fenceSide = LoadSprite("Assets/Sprites/Objects and buildings/Fences/spr_side_fence.png"),
            fenceLeftEnd = LoadSprite("Assets/Sprites/Objects and buildings/Fences/spr_left_front_fence_ending.png"),
            fenceRightEnd = LoadSprite("Assets/Sprites/Objects and buildings/Fences/spr_right_front_fence_ending.png"),
            fenceRightCorner = LoadSprite("Assets/Sprites/Objects and buildings/Fences/spr_front_fence_right_corner.png"),
            tent = LoadSprite(CustomSpritesDir1 + "/spr_tent.png"),
            campfire = LoadSprite(CustomSpritesDir1 + "/spr_campfire.png"),
            log = LoadSprite(CustomSpritesDir1 + "/spr_log_horizontal.png"),
            stump = LoadSprite(CustomSpritesDir1 + "/spr_tree_stump.png"),
            signpost = LoadSprite(CustomSpritesDir1 + "/spr_signpost.png"),
            cart = LoadSprite(CustomSpritesDir1 + "/spr_wooden_cart.png"),
            treeRed = LoadSprite(CustomSpritesDir1 + "/spr_tree_autumn_red.png"),
            treeOrange = LoadSprite(CustomSpritesDir1 + "/spr_tree_autumn_orange.png"),
            treeYellow = LoadSprite(CustomSpritesDir2 + "/spr_tree_autumn_yellow.png"),
            fallenTrunk = LoadSprite(CustomSpritesDir2 + "/spr_fallen_trunk.png"),
            tallPillar = LoadSprite(CustomSpritesDir2 + "/spr_tall_pillar.png"),
            ruinPillar = LoadSprite(CustomSpritesDir1 + "/spr_ruin_pillar.png"),
            ruinFallen = LoadSprite(CustomSpritesDir1 + "/spr_ruin_fallen.png"),
            gravestone = LoadSprite(CustomSpritesDir1 + "/spr_gravestone.png"),
            mushroom = LoadSprite(CustomSpritesDir1 + "/spr_mushroom_red.png"),
            flowers = LoadSprite(CustomSpritesDir1 + "/spr_flowers_patch.png"),
            fern = LoadSprite(CustomSpritesDir1 + "/spr_fern.png")
        };
    }

    private static void ConfigureCustomSprites()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        List<string> dirs = new List<string>();
        if (AssetDatabase.IsValidFolder(CustomSpritesDir1)) dirs.Add(CustomSpritesDir1);
        if (AssetDatabase.IsValidFolder(CustomSpritesDir2)) dirs.Add(CustomSpritesDir2);
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", dirs.ToArray());

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            bool smoothFilter = path.EndsWith("spr_mist.png") || path.EndsWith("spr_portal_dark.png")
                || path.EndsWith("spr_sunbeam.png") || path.EndsWith("spr_firefly.png");
            FilterMode targetFilter = smoothFilter ? FilterMode.Bilinear : FilterMode.Point;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (Mathf.Abs(importer.spritePixelsPerUnit - 16f) > 0.01f) { importer.spritePixelsPerUnit = 16f; changed = true; }
            if (importer.filterMode != targetFilter) { importer.filterMode = targetFilter; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }

            if (changed) importer.SaveAndReimport();
        }
    }

    private static Sprite LoadSprite(string path)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogWarning("[Final1MapBuilder] Missing sprite at: " + path);
        return s;
    }

    private static GameObject CreateContainer(GameObject parent, string name)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent.transform, false);
        return obj;
    }

    private static GameObject CreateBridge(GameObject parent, string name, Sprite sprite, Vector3 pos, Vector3 scale)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent.transform, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = "Default";
        sr.sortingOrder = -80;
        return obj;
    }

    private static GameObject CreateCampfire(GameObject parent, string name, Sprite sprite, Vector3 pos)
    {
        GameObject obj = CreateBaseCircleProp(parent, name, sprite, pos, new Vector3(0.8f, 0.8f, 1f), 0.34f, 0.14f);
        AddPointLight2D(obj, "WarmGlow", Vector3.zero, new Color(1f, 0.56f, 0.18f, 1f), 2.1f, 1.0f, 6.4f, 0.62f);
        return obj;
    }

    private static void PlaceMap1Torches(GameObject mapRoot)
    {
        Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Vegetation/Torche.png");
        List<Sprite> torchFrames = new List<Sprite>();
        if (subAssets != null)
        {
            foreach (Object o in subAssets)
            {
                if (o is Sprite s) torchFrames.Add(s);
            }
            torchFrames.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        }

        if (torchFrames.Count == 0)
        {
            Debug.LogWarning("[Final1MapBuilder] No Torche sprites found at Assets/Sprites/Vegetation/Torche.png");
            return;
        }

        // Reuse Unlit 2D material so torch flames glow vividly in dark Map 1
        Material unlitMat = AssetDatabase.LoadAssetAtPath<Material>(CustomSpritesDir1 + "/PortalUnlit.mat");
        if (unlitMat == null)
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (unlitShader != null)
            {
                unlitMat = new Material(unlitShader);
                AssetDatabase.CreateAsset(unlitMat, CustomSpritesDir1 + "/PortalUnlit.mat");
                AssetDatabase.SaveAssets();
            }
        }

        GameObject torchesRoot = CreateContainer(mapRoot, "Torches");
        (string name, Vector2 pos)[] spots =
        {
            // NW Camp & West road
            ("Torch_NWCamp_West", new Vector2(-17.8f, 4.1f)),
            ("Torch_NWCamp_Gate", new Vector2(-14.2f, 2.8f)),
            ("Torch_WestJunction", new Vector2(-6.3f, 1.1f)),
            // Top Bridge (both ends)
            ("Torch_TopBridge_W", new Vector2(-4.6f, 5.2f)),
            ("Torch_TopBridge_E", new Vector2(-0.6f, 5.2f)),
            // SW Camp & Cobblestone Road
            ("Torch_SWCamp_West", new Vector2(-17.8f, -5.2f)),
            ("Torch_SWCamp_Exit", new Vector2(-11.5f, -5.8f)),
            ("Torch_Cobble_West", new Vector2(-6.4f, -4.4f)),
            ("Torch_Cobble_East", new Vector2(-1.6f, -4.4f)),
            // Bottom Bridge (both ends)
            ("Torch_BottomBridge_W", new Vector2(2.5f, -4.3f)),
            ("Torch_BottomBridge_E", new Vector2(6.5f, -4.3f)),
            // East Crossroads & North Road
            ("Torch_EastPath_N", new Vector2(5.2f, 4.1f)),
            ("Torch_NorthRoad", new Vector2(10.0f, 6.4f)),
            ("Torch_EastCrossroads", new Vector2(9.9f, 0.6f)),
            // NE & SE Ruins / Graveyards
            ("Torch_NERuins", new Vector2(12.4f, 4.5f)),
            ("Torch_SERuins", new Vector2(11.3f, -4.8f)),
            // Flanking the Dark Portal at East exit
            ("Torch_Portal_North", new Vector2(16.1f, -3.1f)),
            ("Torch_Portal_South", new Vector2(16.1f, -5.5f))
        };

        Vector3 torchScale = new Vector3(3.1f, 3.1f, 1f); // 32px at PPU=100 -> ~1.0 world unit tall
        foreach (var spot in spots)
        {
            GameObject tObj = new GameObject(spot.name);
            tObj.transform.SetParent(torchesRoot.transform, false);
            tObj.transform.localPosition = new Vector3(spot.pos.x, spot.pos.y, 0f);
            tObj.transform.localScale = torchScale;

            SpriteRenderer sr = tObj.AddComponent<SpriteRenderer>();
            sr.sprite = torchFrames[0];
            sr.sortingLayerName = "Default";
            sr.sortingOrder = Mathf.RoundToInt(-spot.pos.y * 10f) + 2;
            if (unlitMat != null) sr.sharedMaterial = unlitMat;

            // No solid collider on torches so player runs smoothly past bridge corners, cobblestone road, and crossroads.

            Light2D light2d = AddPointLight2D(tObj, "TorchLight", new Vector3(0f, 0.04f, 0f),
                new Color(1f, 0.62f, 0.22f, 1f), 1.45f, 0.55f, 4.2f, 0.65f);

            AnimatedTorch anim = tObj.AddComponent<AnimatedTorch>();
            SerializedObject so = new SerializedObject(anim);
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("torchLight").objectReferenceValue = light2d;
            SerializedProperty fProp = so.FindProperty("frames");
            fProp.arraySize = torchFrames.Count;
            for (int i = 0; i < torchFrames.Count; i++)
            {
                fProp.GetArrayElementAtIndex(i).objectReferenceValue = torchFrames[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static Light2D AddPointLight2D(GameObject parent, string name, Vector3 localPos, Color color, float intensity, float innerRadius, float outerRadius, float falloff)
    {
        GameObject lightObj = new GameObject(name);
        lightObj.transform.SetParent(parent.transform, false);
        lightObj.transform.localPosition = localPos;
        Light2D light2d = lightObj.AddComponent<Light2D>();
        light2d.lightType = Light2D.LightType.Point;
        light2d.color = color;
        light2d.intensity = intensity;
        light2d.pointLightInnerRadius = innerRadius;
        light2d.pointLightOuterRadius = outerRadius;
        light2d.falloffIntensity = falloff;
        return light2d;
    }

    private static void ConfigurePlayerCollider(GameObject playerObj)
    {
        if (playerObj == null) return;
        CapsuleCollider2D cap = playerObj.GetComponent<CapsuleCollider2D>();
        if (cap != null)
        {
            // Compact top-down 2.5D foot/lower-body capsule covering local y=0 for enemy projectiles while sliding smoothly around obstacles.
            cap.direction = CapsuleDirection2D.Vertical;
            cap.size = new Vector2(0.54f, 0.56f);
            cap.offset = new Vector2(0f, -0.17f);
            EditorUtility.SetDirty(cap);
        }
    }

    private static GameObject PlaceTree(GameObject parent, string name, Sprite sprite, Vector2 pos, Vector3 scale)
    {
        return CreateBaseCircleProp(parent, name, sprite, new Vector3(pos.x, pos.y, 0f), scale, 0.22f, 0.04f);
    }

    private static GameObject CreateVisualProp(GameObject parent, string name, Sprite sprite, Vector3 pos, Vector3 scale)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent.transform, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = "Default";
        sr.sortingOrder = Mathf.RoundToInt(-pos.y * 10f);
        return obj;
    }

    private static GameObject CreateBaseCircleProp(GameObject parent, string name, Sprite sprite, Vector3 pos, Vector3 scale, float widthRatio, float bottomPadFrac, bool isIndestructible = true)
    {
        GameObject obj = CreateVisualProp(parent, name, sprite, pos, scale);
        if (sprite != null)
        {
            Bounds b = sprite.bounds;
            float r = Mathf.Max(0.02f, b.size.x * widthRatio * 0.5f);
            CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
            col.radius = r;
            col.offset = new Vector2(b.center.x, b.min.y + r + b.size.y * bottomPadFrac);
            if (isIndestructible) obj.AddComponent<Indestructible>();
        }
        return obj;
    }

    private static GameObject CreateBaseCapsuleProp(GameObject parent, string name, Sprite sprite, Vector3 pos, Vector3 scale, float widthRatio, float heightRatio, float bottomPadFrac, bool isIndestructible = true)
    {
        GameObject obj = CreateVisualProp(parent, name, sprite, pos, scale);
        if (sprite != null)
        {
            Bounds b = sprite.bounds;
            float w = Mathf.Max(0.04f, b.size.x * widthRatio);
            float h = Mathf.Max(0.04f, b.size.y * heightRatio);
            CapsuleCollider2D cap = obj.AddComponent<CapsuleCollider2D>();
            cap.direction = w >= h ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;
            cap.size = new Vector2(w, h);
            cap.offset = new Vector2(b.center.x, b.min.y + h * 0.5f + b.size.y * bottomPadFrac);
            if (isIndestructible) obj.AddComponent<Indestructible>();
        }
        return obj;
    }

    private static GameObject CreateRotatedBaseCapsuleProp(GameObject parent, string name, Sprite sprite, Vector3 pos, Vector3 scale, float zRot, float widthRatio, float heightRatio, float bottomPadFrac, bool isIndestructible = true)
    {
        GameObject obj = CreateBaseCapsuleProp(parent, name, sprite, pos, scale, widthRatio, heightRatio, bottomPadFrac, isIndestructible);
        obj.transform.localRotation = Quaternion.Euler(0f, 0f, zRot);
        return obj;
    }

    private static GameObject CreateBaseBoxProp(GameObject parent, string name, Sprite sprite, Vector3 pos, Vector3 scale, float widthRatio, float heightRatio, float bottomPadFrac, bool isIndestructible = true)
    {
        GameObject obj = CreateVisualProp(parent, name, sprite, pos, scale);
        if (sprite != null)
        {
            Bounds b = sprite.bounds;
            float w = Mathf.Max(0.04f, b.size.x * widthRatio);
            float h = Mathf.Max(0.04f, b.size.y * heightRatio);
            BoxCollider2D box = obj.AddComponent<BoxCollider2D>();
            box.size = new Vector2(w, h);
            box.offset = new Vector2(b.center.x, b.min.y + h * 0.5f + b.size.y * bottomPadFrac);
            if (isIndestructible) obj.AddComponent<Indestructible>();
        }
        return obj;
    }

    private static GameObject CreateProp(GameObject parent, string name, Sprite sprite, Vector3 pos, Vector3 scale, bool addCircleCol, float colRadius, bool isIndestructible = true)
    {
        GameObject obj = CreateVisualProp(parent, name, sprite, pos, scale);
        if (addCircleCol)
        {
            CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
            col.radius = colRadius;
            col.offset = new Vector2(0f, -0.2f * colRadius);
            if (isIndestructible) obj.AddComponent<Indestructible>();
        }
        return obj;
    }

    private static GameObject CreateRotatedProp(GameObject parent, string name, Sprite sprite, Vector3 pos, Vector3 scale, float zRot, bool addCircleCol, float colRadius)
    {
        GameObject obj = CreateProp(parent, name, sprite, pos, scale, addCircleCol, colRadius);
        obj.transform.localRotation = Quaternion.Euler(0f, 0f, zRot);
        return obj;
    }

    private static GameObject CreateBoxProp(GameObject parent, string name, Sprite sprite, Vector3 pos, Vector3 scale, Vector2 boxSize, bool isIndestructible = true)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent.transform, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = "Default";
        sr.sortingOrder = Mathf.RoundToInt(-pos.y * 10f);
        BoxCollider2D box = obj.AddComponent<BoxCollider2D>();
        box.size = boxSize;
        if (isIndestructible) obj.AddComponent<Indestructible>();
        return obj;
    }

    private static void AttachBreakableLoot(GameObject obj, GameObject goldCoinPrefab, int maxHp, int minCoins, int maxCoins, int minGoldPerCoin, int maxGoldPerCoin, Color splinterColor)
    {
        if (obj == null) return;
        // Kinematic Rigidbody2D ensures trigger-only weapons without Rigidbody2D (Staff MagicLaser) trigger OnTriggerStay2D reliably.
        Rigidbody2D rb = obj.GetComponent<Rigidbody2D>();
        if (rb == null) rb = obj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;

        BreakableLootProp loot = obj.AddComponent<BreakableLootProp>();
        SerializedObject so = new SerializedObject(loot);
        so.FindProperty("maxHealth").intValue = maxHp;
        so.FindProperty("goldCoinPrefab").objectReferenceValue = goldCoinPrefab;
        so.FindProperty("dropChance").floatValue = 1f;
        so.FindProperty("minCoins").intValue = minCoins;
        so.FindProperty("maxCoins").intValue = maxCoins;
        so.FindProperty("minGoldPerCoin").intValue = minGoldPerCoin;
        so.FindProperty("maxGoldPerCoin").intValue = maxGoldPerCoin;
        so.FindProperty("splinterColor").colorValue = splinterColor;
        so.FindProperty("splinterCount").intValue = maxHp >= 2 ? 10 : 7;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildHorizontalFence(GameObject parent, string baseName, Sprite leftEnd, Sprite mid, Sprite rightEnd, float startX, float y, int count, float step, Vector3 scale)
    {
        for (int i = 0; i < count; i++)
        {
            Sprite sp = (i == 0 && leftEnd != null) ? leftEnd : ((i == count - 1 && rightEnd != null) ? rightEnd : mid);
            CreateVisualProp(parent, $"{baseName}_{i}", sp, new Vector3(startX + i * step, y, 0f), scale);
        }

        // Single continuous rounded rail collider along the fence base so player slides cleanly with zero tile seams
        float endX = startX + (count - 1) * step;
        AddFenceRailCollider(parent, baseName + "_Rail", new Vector2(startX - 0.16f, y - 0.10f), new Vector2(endX + 0.16f, y - 0.10f), 0.24f);
    }

    private static void BuildVerticalFence(GameObject parent, string baseName, Sprite side, float x, float startY, int count, float step, Vector3 scale)
    {
        for (int i = 0; i < count; i++)
            CreateVisualProp(parent, $"{baseName}_{i}", side, new Vector3(x, startY - i * step, 0f), scale);

        float endY = startY - (count - 1) * step;
        AddFenceRailCollider(parent, baseName + "_Rail", new Vector2(x, startY + 0.12f), new Vector2(x, endY - 0.12f), 0.24f);
    }

    private static void BuildDiagonalFence(GameObject parent, string baseName, Sprite sprite, Vector2 start, Vector2 stepVec, int count, Vector3 scale)
    {
        for (int i = 0; i < count; i++)
            CreateVisualProp(parent, $"{baseName}_{i}", sprite, new Vector3(start.x + i * stepVec.x, start.y + i * stepVec.y, 0f), scale);

        Vector2 end = start + stepVec * (count - 1);
        Vector2 dir = (end - start).normalized;
        AddFenceRailCollider(parent, baseName + "_Rail", start - dir * 0.16f + new Vector2(0f, -0.08f), end + dir * 0.16f + new Vector2(0f, -0.08f), 0.24f);
    }

    private static void AddFenceRailCollider(GameObject parent, string name, Vector2 p0, Vector2 p1, float thickness)
    {
        GameObject rail = new GameObject(name);
        rail.transform.SetParent(parent.transform, false);
        Vector2 mid = (p0 + p1) * 0.5f;
        Vector2 delta = p1 - p0;
        float length = delta.magnitude;
        float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

        rail.transform.localPosition = new Vector3(mid.x, mid.y, 0f);
        rail.transform.localRotation = Quaternion.Euler(0f, 0f, angle);

        CapsuleCollider2D cap = rail.AddComponent<CapsuleCollider2D>();
        cap.direction = CapsuleDirection2D.Horizontal;
        cap.size = new Vector2(Mathf.Max(thickness, length), thickness);
        rail.AddComponent<Indestructible>();
    }

    private static void AddBox(GameObject parent, Vector2 offset, Vector2 size)
    {
        BoxCollider2D box = parent.AddComponent<BoxCollider2D>();
        box.offset = offset;
        box.size = size;
    }

    private static void AddPolygon(GameObject parent, Vector2[] points)
    {
        PolygonCollider2D poly = parent.AddComponent<PolygonCollider2D>();
        poly.pathCount = 1;
        poly.SetPath(0, points);
    }

    private static void AddCapsule(GameObject parent, Vector2 offset, Vector2 size)
    {
        CapsuleCollider2D cap = parent.AddComponent<CapsuleCollider2D>();
        cap.offset = offset;
        cap.size = size;
        cap.direction = size.x > size.y ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;
    }

    private static GameObject SpawnPrefab(GameObject prefab, Transform parent, string name, Vector3 pos)
    {
        if (prefab == null) return null;
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        if (inst != null)
        {
            inst.name = name;
            inst.transform.position = pos;
        }
        return inst;
    }

    private static void AttachStartMenuFromButtonMenu(Scene targetScene)
    {
        GameObject clonedCanvas = null;
        Button playBtn = null;
        Button guideBtn = null;
        GameObject guidePanel = null;
        Button closeGuideBtn = null;

        if (File.Exists(ButtonMenuScenePath))
        {
            Scene menuScene = EditorSceneManager.OpenScene(ButtonMenuScenePath, OpenSceneMode.Additive);
            GameObject sourceCanvas = null;
            foreach (GameObject rootObj in menuScene.GetRootGameObjects())
            {
                if (rootObj.name == "MainMenuCanvas")
                {
                    sourceCanvas = rootObj;
                    break;
                }
            }

            if (sourceCanvas != null)
            {
                clonedCanvas = Object.Instantiate(sourceCanvas);
                clonedCanvas.name = "MainMenuCanvas";
                SceneManager.MoveGameObjectToScene(clonedCanvas, targetScene);
            }
            EditorSceneManager.CloseScene(menuScene, true);
            SceneManager.SetActiveScene(targetScene);

            if (clonedCanvas != null)
            {
                MainMenuController oldController = clonedCanvas.GetComponent<MainMenuController>();
                if (oldController != null)
                {
                    SerializedObject oldSo = new SerializedObject(oldController);
                    playBtn = oldSo.FindProperty("playButton")?.objectReferenceValue as Button;
                    guideBtn = oldSo.FindProperty("guideButton")?.objectReferenceValue as Button;
                    guidePanel = oldSo.FindProperty("guidePanel")?.objectReferenceValue as GameObject;
                    closeGuideBtn = oldSo.FindProperty("closeGuideButton")?.objectReferenceValue as Button;
                    Object.DestroyImmediate(oldController);
                }
            }
        }

        if (clonedCanvas == null)
        {
            // Self-contained fallback matching MainMenuSetup.cs when buttonmenu.unity is absent
            clonedCanvas = BuildStartMenuCanvasDirect(out playBtn, out guideBtn, out guidePanel, out closeGuideBtn);
            if (clonedCanvas == null) return;
            SceneManager.MoveGameObjectToScene(clonedCanvas, targetScene);
            SceneManager.SetActiveScene(targetScene);
        }

        if (clonedCanvas.TryGetComponent(out Canvas canvas)) canvas.sortingOrder = 100;

        Final1StartMenuOverlay overlay = clonedCanvas.AddComponent<Final1StartMenuOverlay>();
        SerializedObject overlaySo = new SerializedObject(overlay);
        overlaySo.FindProperty("playButton").objectReferenceValue = playBtn;
        overlaySo.FindProperty("guideButton").objectReferenceValue = guideBtn;
        overlaySo.FindProperty("guidePanel").objectReferenceValue = guidePanel;
        overlaySo.FindProperty("closeGuideButton").objectReferenceValue = closeGuideBtn;

        List<GameObject> gameplayCanvases = new List<GameObject>();
        GameObject hud = GameObject.Find("PlayerHUD");
        if (hud != null) gameplayCanvases.Add(hud);
        GameObject uiCanvas = GameObject.Find("UI Canvas");
        if (uiCanvas != null) gameplayCanvases.Add(uiCanvas);
        GameObject pauseCanvas = GameObject.Find("PauseCanvas");
        if (pauseCanvas != null) gameplayCanvases.Add(pauseCanvas);

        SerializedProperty arrProp = overlaySo.FindProperty("gameplayCanvasesToToggle");
        arrProp.arraySize = gameplayCanvases.Count;
        for (int i = 0; i < gameplayCanvases.Count; i++)
            arrProp.GetArrayElementAtIndex(i).objectReferenceValue = gameplayCanvases[i];

        overlaySo.ApplyModifiedPropertiesWithoutUndo();
        AddStartMenuMuteButton(clonedCanvas);
        EditorUtility.SetDirty(clonedCanvas);
    }

    private static GameObject BuildStartMenuCanvasDirect(
        out Button playBtn,
        out Button guideBtn,
        out GameObject guidePanel,
        out Button closeBtn)
    {
        playBtn = null;
        guideBtn = null;
        guidePanel = null;
        closeBtn = null;

        Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSpritesDir}/bg_mainmenu.png");
        Sprite bannerSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSpritesDir}/banner_title.png");
        Sprite btnNormalSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSpritesDir}/btn_wood_normal.png");
        Sprite btnPressedSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSpritesDir}/btn_wood_pressed.png");
        Sprite swordSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSpritesDir}/Sword.png");

        TMP_FontAsset pixelFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{UiSpritesDir}/Gixel SDF.asset");
        TMP_FontAsset vnFont = TMP_Settings.defaultFontAsset;
        if (vnFont == null)
        {
            string[] guids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
            if (guids.Length > 0) vnFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        GameObject canvasGO = new GameObject("MainMenuCanvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();
        canvasGO.AddComponent<CanvasGroup>();

        // Background
        GameObject bgGO = CreateMenuUiObject("Background", canvasGO.transform);
        StretchMenuRect(bgGO.GetComponent<RectTransform>());
        Image bgImg = bgGO.AddComponent<Image>();
        bgImg.sprite = bgSprite;
        bgImg.preserveAspect = false;
        bgImg.raycastTarget = false;

        // TitleBanner
        GameObject bannerGO = CreateMenuUiObject("TitleBanner", canvasGO.transform);
        RectTransform bannerRT = bannerGO.GetComponent<RectTransform>();
        bannerRT.anchorMin = new Vector2(0.5f, 0.5f);
        bannerRT.anchorMax = new Vector2(0.5f, 0.5f);
        bannerRT.sizeDelta = new Vector2(560f, 330f);
        bannerRT.anchoredPosition = new Vector2(0f, 145f);
        Image bannerImg = bannerGO.AddComponent<Image>();
        bannerImg.sprite = bannerSprite;
        bannerImg.preserveAspect = true;
        bannerImg.raycastTarget = false;

        // TitleText ("FOREST\nQUEST")
        GameObject titleTextGO = CreateMenuUiObject("TitleText", bannerGO.transform);
        StretchMenuRect(titleTextGO.GetComponent<RectTransform>(), new Vector2(45f, 40f), new Vector2(-45f, -40f));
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
            new Color(1f, 0.62f, 0.05f, 1f));
        titleTMP.raycastTarget = false;
        if (pixelFont != null) titleTMP.font = pixelFont;

        // ButtonsContainer
        GameObject btnContainer = CreateMenuUiObject("ButtonsContainer", canvasGO.transform);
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

        playBtn = CreateStartMenuWoodButton("PlayButton", btnContainer.transform, "CHƠI",
            new Vector2(330f, 92f), 34, btnNormalSprite, btnPressedSprite, swordSprite, true, vnFont);
        guideBtn = CreateStartMenuWoodButton("GuideButton", btnContainer.transform, "HƯỚNG DẪN",
            new Vector2(330f, 92f), 32, btnNormalSprite, btnPressedSprite, swordSprite, false, vnFont);

        // GuidePanel (hidden by default)
        guidePanel = CreateMenuUiObject("GuidePanel", canvasGO.transform);
        StretchMenuRect(guidePanel.GetComponent<RectTransform>());
        Image dimImg = guidePanel.AddComponent<Image>();
        dimImg.color = new Color(0f, 0f, 0f, 0.72f);
        dimImg.raycastTarget = true;

        GameObject frameGO = CreateMenuUiObject("WoodFrame", guidePanel.transform);
        RectTransform frameRT = frameGO.GetComponent<RectTransform>();
        frameRT.anchorMin = new Vector2(0.5f, 0.5f);
        frameRT.anchorMax = new Vector2(0.5f, 0.5f);
        frameRT.sizeDelta = new Vector2(820f, 540f);
        frameRT.anchoredPosition = Vector2.zero;
        Image frameImg = frameGO.AddComponent<Image>();
        frameImg.sprite = bannerSprite;
        frameImg.preserveAspect = false;

        GameObject headerGO = CreateMenuUiObject("HeaderText", frameGO.transform);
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
        if (vnFont != null) headerTMP.font = vnFont;

        GameObject contentGO = CreateMenuUiObject("GuideContentText", frameGO.transform);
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
            "  Tiêu diệt toàn bộ quái vật (Slime, Ghost, Grape) và bước vào cổng dịch chuyển!";
        contentTMP.fontSize = 22;
        contentTMP.alignment = TextAlignmentOptions.TopLeft;
        contentTMP.color = new Color(0.98f, 0.95f, 0.86f, 1f);
        contentTMP.lineSpacing = 8f;
        if (vnFont != null) contentTMP.font = vnFont;

        closeBtn = CreateStartMenuWoodButton("CloseButton", frameGO.transform, "ĐÓNG",
            new Vector2(230f, 70f), 28, btnNormalSprite, btnPressedSprite, null, false, vnFont);
        RectTransform closeRT = closeBtn.GetComponent<RectTransform>();
        closeRT.anchorMin = new Vector2(0.5f, 0f);
        closeRT.anchorMax = new Vector2(0.5f, 0f);
        closeRT.anchoredPosition = new Vector2(0f, 76f);

        guidePanel.SetActive(false);
        return canvasGO;
    }

    private static Button CreateStartMenuWoodButton(
        string name, Transform parent, string labelText, Vector2 size, float fontSize,
        Sprite normalSprite, Sprite pressedSprite, Sprite swordSprite, bool showSwordByDefault, TMP_FontAsset font)
    {
        GameObject btnGO = CreateMenuUiObject(name, parent);
        btnGO.GetComponent<RectTransform>().sizeDelta = size;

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

        GameObject labelGO = CreateMenuUiObject("Label", btnGO.transform);
        StretchMenuRect(labelGO.GetComponent<RectTransform>(), new Vector2(12f, 6f), new Vector2(-12f, -6f));
        TextMeshProUGUI tmp = labelGO.AddComponent<TextMeshProUGUI>();
        tmp.text = labelText;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;

        if (swordSprite != null)
        {
            GameObject swordGO = CreateMenuUiObject("SwordIcon", btnGO.transform);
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
            hoverSO.ApplyModifiedPropertiesWithoutUndo();

            swordGO.SetActive(showSwordByDefault);
        }

        return btn;
    }

    private static GameObject CreateMenuUiObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchMenuRect(RectTransform rt, Vector2 offsetMin = default, Vector2 offsetMax = default)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    // =========================================================================
    // AUDIO IMPORT SETTINGS, CAMPAIGN AUDIO MANAGER & VOLUME/MUTE UI
    // =========================================================================
    private static void ConfigureAudioImportSettings()
    {
        ConfigureAudioFolder($"{AudioRootDir}/BGM", true, AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis, 0.70f, false);
        ConfigureAudioFolder($"{AudioRootDir}/Ambience", true, AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis, 0.70f, false);
        ConfigureAudioFolder($"{AudioRootDir}/SFX", false, AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.ADPCM, 0.80f, true);
    }

    private static void ConfigureAudioFolder(string folderPath, bool loadInBg, AudioClipLoadType loadType, AudioCompressionFormat format, float quality, bool forceMono)
    {
        if (!AssetDatabase.IsValidFolder(folderPath)) return;
        string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { folderPath });
        for (int i = 0; i < guids.Length; i++)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
            AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer == null) continue;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            bool changed = false;

            if (importer.forceToMono != forceMono) { importer.forceToMono = forceMono; changed = true; }
            if (importer.loadInBackground != loadInBg) { importer.loadInBackground = loadInBg; changed = true; }
            if (settings.loadType != loadType) { settings.loadType = loadType; changed = true; }
            if (settings.compressionFormat != format) { settings.compressionFormat = format; changed = true; }
            if (format == AudioCompressionFormat.Vorbis && !Mathf.Approximately(settings.quality, quality))
            {
                settings.quality = quality;
                changed = true;
            }

            if (changed)
            {
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }
    }

    private static void SetupCampaignAudioAndVolumeUI(GameObject playerObj)
    {
        // 1. Create or rebuild [CampaignAudioManager] with all 28 curated CC0 clips wired
        GameObject existingMgr = GameObject.Find("[CampaignAudioManager]");
        if (existingMgr != null) Object.DestroyImmediate(existingMgr);

        GameObject mgrObj = new GameObject("[CampaignAudioManager]");
        CampaignAudioManager mgr = mgrObj.AddComponent<CampaignAudioManager>();
        SerializedObject so = new SerializedObject(mgr);

        AssignClip(so, "bgmMainMenu", $"{AudioRootDir}/BGM/bgm_main_menu.ogg");
        AssignClip(so, "bgmMap2Bright", $"{AudioRootDir}/BGM/bgm_map2_bright.mp3");
        AssignClip(so, "bgmMap1Gloomy", $"{AudioRootDir}/BGM/bgm_map1_gloomy.ogg");
        AssignClip(so, "bgmGameOverStinger", $"{AudioRootDir}/BGM/bgm_gameover_stinger.ogg");

        AssignClip(so, "ambForestDay", $"{AudioRootDir}/Ambience/amb_forest_day.mp3");
        AssignClip(so, "ambForestNight", $"{AudioRootDir}/Ambience/amb_forest_night.wav");

        AssignClip(so, "sfxSwordSwing", $"{AudioRootDir}/SFX/sfx_sword_swing.wav");
        AssignClip(so, "sfxBowShoot", $"{AudioRootDir}/SFX/sfx_bow_shoot.wav");
        AssignClip(so, "sfxStaffLaser", $"{AudioRootDir}/SFX/sfx_staff_laser.ogg");
        AssignClip(so, "sfxDash", $"{AudioRootDir}/SFX/sfx_dash.wav");
        AssignClip(so, "sfxWeaponSwitch", $"{AudioRootDir}/SFX/sfx_weapon_switch.ogg");
        AssignClip(so, "sfxFootstepGrass", $"{AudioRootDir}/SFX/sfx_footstep_grass.ogg");

        AssignClip(so, "sfxEnemyHit", $"{AudioRootDir}/SFX/sfx_enemy_hit.ogg");
        AssignClip(so, "sfxEnemyDieSlime", $"{AudioRootDir}/SFX/sfx_enemy_die_slime.ogg");
        AssignClip(so, "sfxEnemyDieDark", $"{AudioRootDir}/SFX/sfx_enemy_die_dark.ogg");
        AssignClip(so, "sfxPlayerHurt", $"{AudioRootDir}/SFX/sfx_player_hurt.ogg");
        AssignClip(so, "sfxPlayerDie", $"{AudioRootDir}/SFX/sfx_player_die.ogg");

        AssignClip(so, "sfxWoodHit", $"{AudioRootDir}/SFX/sfx_wood_hit.ogg");
        AssignClip(so, "sfxWoodBreak", $"{AudioRootDir}/SFX/sfx_wood_break.ogg");
        AssignClip(so, "sfxCoinPickup", $"{AudioRootDir}/SFX/sfx_coin_pickup.ogg");
        AssignClip(so, "sfxHeartPickup", $"{AudioRootDir}/SFX/sfx_heart_pickup.ogg");

        AssignClip(so, "sfxPortalLocked", $"{AudioRootDir}/SFX/sfx_portal_locked.ogg");
        AssignClip(so, "sfxPortalUnlock", $"{AudioRootDir}/SFX/sfx_portal_unlock.ogg");
        AssignClip(so, "sfxPortalEnter", $"{AudioRootDir}/SFX/sfx_portal_enter.wav");
        AssignClip(so, "sfxPortalArrive", $"{AudioRootDir}/SFX/sfx_portal_arrive.ogg");

        AssignClip(so, "sfxUiHover", $"{AudioRootDir}/SFX/sfx_ui_hover.ogg");
        AssignClip(so, "sfxUiClick", $"{AudioRootDir}/SFX/sfx_ui_click.wav");
        AssignClip(so, "sfxUiPlayStart", $"{AudioRootDir}/SFX/sfx_ui_play_start.wav");

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(mgrObj);

        // 2. Attach non-invasive PlayerAudioBridge on Player (only in campaign scenes, never touching Player prefab)
        if (playerObj != null && playerObj.GetComponent<PlayerAudioBridge>() == null)
        {
            playerObj.AddComponent<PlayerAudioBridge>();
            EditorUtility.SetDirty(playerObj);
        }

        // 3. Inject Volume Sliders + Mute Toggle into PauseCanvas/PausePanel (unpack scene instance only, never touching PauseCanvas.prefab)
        InjectPausePanelAudioControls();
    }

    private static void AssignClip(SerializedObject so, string propName, string assetPath)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
        SerializedProperty p = so.FindProperty(propName);
        if (p != null) p.objectReferenceValue = clip;
    }

    private static void AddStartMenuMuteButton(GameObject menuCanvas)
    {
        if (menuCanvas == null) return;
        Transform existing = menuCanvas.transform.Find("MuteToggleButton");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        Sprite btnNormal = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSpritesDir}/btn_wood_normal.png");
        Sprite btnPressed = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSpritesDir}/btn_wood_pressed.png");
        TMP_FontAsset vnFont = ResolveCampaignVietnameseFont();

        Button muteBtn = CreateStartMenuWoodButton("MuteToggleButton", menuCanvas.transform, "ÂM THANH: BẬT",
            new Vector2(215f, 54f), 20f, btnNormal, btnPressed, null, false, vnFont);
        RectTransform rt = muteBtn.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-24f, -24f);

        // Place behind GuidePanel so Guide modal stays cleanly on top when opened
        Transform guidePanel = menuCanvas.transform.Find("GuidePanel");
        if (guidePanel != null) muteBtn.transform.SetSiblingIndex(guidePanel.GetSiblingIndex());

        TMP_Text label = muteBtn.GetComponentInChildren<TMP_Text>(true);
        AudioSettingsUI ui = muteBtn.gameObject.AddComponent<AudioSettingsUI>();
        SerializedObject uso = new SerializedObject(ui);
        uso.FindProperty("muteButton").objectReferenceValue = muteBtn;
        uso.FindProperty("muteButtonLabel").objectReferenceValue = label;
        uso.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void InjectPausePanelAudioControls()
    {
        GameObject pauseCanvas = GameObject.Find("PauseCanvas");
        if (pauseCanvas == null) return;

        if (PrefabUtility.IsPartOfPrefabInstance(pauseCanvas))
        {
            PrefabUtility.UnpackPrefabInstance(pauseCanvas, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        }

        Transform pausePanel = pauseCanvas.transform.Find("PausePanel");
        if (pausePanel == null) return;

        Transform oldBar = pausePanel.Find("AudioControlsBar");
        if (oldBar != null) Object.DestroyImmediate(oldBar.gameObject);

        // Shift WoodFrame slightly upward so AudioControlsBar sits cleanly beneath with zero overlap
        Transform woodFrame = pausePanel.Find("WoodFrame");
        if (woodFrame != null && woodFrame.TryGetComponent(out RectTransform frameRT))
        {
            frameRT.anchoredPosition = new Vector2(0f, 58f);
        }

        Sprite bannerSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSpritesDir}/banner_title.png");
        Sprite btnNormal = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSpritesDir}/btn_wood_normal.png");
        Sprite btnPressed = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSpritesDir}/btn_wood_pressed.png");
        TMP_FontAsset vnFont = ResolveCampaignVietnameseFont();

        GameObject bar = CreateMenuUiObject("AudioControlsBar", pausePanel);
        RectTransform barRT = bar.GetComponent<RectTransform>();
        barRT.anchorMin = new Vector2(0.5f, 0.5f);
        barRT.anchorMax = new Vector2(0.5f, 0.5f);
        barRT.sizeDelta = new Vector2(540f, 134f);
        barRT.anchoredPosition = new Vector2(0f, -264f);

        Image barBg = bar.AddComponent<Image>();
        barBg.sprite = bannerSprite;
        barBg.color = new Color(0.95f, 0.90f, 0.84f, 0.97f);
        barBg.preserveAspect = false;

        Slider bgmSlider = CreateWoodVolumeSlider(bar.transform, "BgmSliderRow", "Nhạc nền: 75%", new Vector2(-78f, 24f), vnFont, out TMP_Text bgmText);
        Slider sfxSlider = CreateWoodVolumeSlider(bar.transform, "SfxSliderRow", "Hiệu ứng: 85%", new Vector2(-78f, -26f), vnFont, out TMP_Text sfxText);

        Button muteBtn = CreateStartMenuWoodButton("PauseMuteButton", bar.transform, "ÂM THANH: BẬT",
            new Vector2(148f, 62f), 16f, btnNormal, btnPressed, null, false, vnFont);
        RectTransform muteRT = muteBtn.GetComponent<RectTransform>();
        muteRT.anchorMin = new Vector2(0.5f, 0.5f);
        muteRT.anchorMax = new Vector2(0.5f, 0.5f);
        muteRT.anchoredPosition = new Vector2(168f, -1f);
        TMP_Text muteLbl = muteBtn.GetComponentInChildren<TMP_Text>(true);

        AudioSettingsUI settingsUi = bar.AddComponent<AudioSettingsUI>();
        SerializedObject uso = new SerializedObject(settingsUi);
        uso.FindProperty("bgmSlider").objectReferenceValue = bgmSlider;
        uso.FindProperty("bgmValueText").objectReferenceValue = bgmText;
        uso.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
        uso.FindProperty("sfxValueText").objectReferenceValue = sfxText;
        uso.FindProperty("muteButton").objectReferenceValue = muteBtn;
        uso.FindProperty("muteButtonLabel").objectReferenceValue = muteLbl;
        uso.FindProperty("unmutedLabel").stringValue = "ÂM: BẬT";
        uso.FindProperty("mutedLabel").stringValue = "ÂM: TẮT";
        uso.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(pauseCanvas);
    }

    private static Slider CreateWoodVolumeSlider(Transform parent, string name, string initialLabel, Vector2 pos, TMP_FontAsset font, out TMP_Text valueText)
    {
        GameObject row = CreateMenuUiObject(name, parent);
        RectTransform rowRT = row.GetComponent<RectTransform>();
        rowRT.anchorMin = new Vector2(0.5f, 0.5f);
        rowRT.anchorMax = new Vector2(0.5f, 0.5f);
        rowRT.sizeDelta = new Vector2(310f, 36f);
        rowRT.anchoredPosition = pos;

        GameObject lblObj = CreateMenuUiObject("Label", row.transform);
        RectTransform lblRT = lblObj.GetComponent<RectTransform>();
        lblRT.anchorMin = new Vector2(0f, 0.5f);
        lblRT.anchorMax = new Vector2(0f, 0.5f);
        lblRT.pivot = new Vector2(0f, 0.5f);
        lblRT.sizeDelta = new Vector2(138f, 32f);
        lblRT.anchoredPosition = new Vector2(0f, 0f);

        TextMeshProUGUI tmp = lblObj.AddComponent<TextMeshProUGUI>();
        tmp.text = initialLabel;
        tmp.fontSize = 16f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.color = new Color(1f, 0.94f, 0.78f, 1f);
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;
        valueText = tmp;

        // Slider Track
        GameObject sliderObj = CreateMenuUiObject("Slider", row.transform);
        RectTransform slRT = sliderObj.GetComponent<RectTransform>();
        slRT.anchorMin = new Vector2(0f, 0.5f);
        slRT.anchorMax = new Vector2(0f, 0.5f);
        slRT.pivot = new Vector2(0f, 0.5f);
        slRT.sizeDelta = new Vector2(162f, 22f);
        slRT.anchoredPosition = new Vector2(142f, 0f);

        GameObject bgObj = CreateMenuUiObject("Background", sliderObj.transform);
        StretchMenuRect(bgObj.GetComponent<RectTransform>(), new Vector2(0f, 5f), new Vector2(0f, -5f));
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.18f, 0.11f, 0.06f, 0.92f);

        GameObject fillArea = CreateMenuUiObject("Fill Area", sliderObj.transform);
        StretchMenuRect(fillArea.GetComponent<RectTransform>(), new Vector2(3f, 6f), new Vector2(-3f, -6f));
        GameObject fillObj = CreateMenuUiObject("Fill", fillArea.transform);
        StretchMenuRect(fillObj.GetComponent<RectTransform>());
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.color = new Color(0.96f, 0.76f, 0.22f, 1f);

        GameObject handleArea = CreateMenuUiObject("Handle Slide Area", sliderObj.transform);
        StretchMenuRect(handleArea.GetComponent<RectTransform>(), new Vector2(8f, 0f), new Vector2(-8f, 0f));
        GameObject handleObj = CreateMenuUiObject("Handle", handleArea.transform);
        RectTransform hRT = handleObj.GetComponent<RectTransform>();
        hRT.sizeDelta = new Vector2(16f, 22f);
        Image handleImg = handleObj.AddComponent<Image>();
        handleImg.color = new Color(1f, 0.94f, 0.70f, 1f);

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.75f;
        slider.fillRect = fillObj.GetComponent<RectTransform>();
        slider.handleRect = hRT;
        slider.targetGraphic = handleImg;
        slider.direction = Slider.Direction.LeftToRight;

        return slider;
    }

    private static TMP_FontAsset ResolveCampaignVietnameseFont()
    {
        if (TMP_Settings.defaultFontAsset != null) return TMP_Settings.defaultFontAsset;
        string[] guids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
        if (guids.Length > 0)
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
        return null;
    }
}
