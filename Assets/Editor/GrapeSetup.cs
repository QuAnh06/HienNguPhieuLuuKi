using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GrapeSetup
{
    private const string SpriteDir = "Assets/Sprites/Enemy/Grape";
    private const string AnimDir = "Assets/Animations/Enemy/Grape";
    private const string PrefabDir = "Assets/Prefabs/Enemies";

    [MenuItem("Tools/Setup Grape Enemy")]
    public static void SetupGrapeEnemy()
    {
        Debug.Log("[GrapeSetup] Starting Grape Enemy Setup...");

        try
        {
            if (!Directory.Exists(AnimDir)) Directory.CreateDirectory(AnimDir);
            if (!Directory.Exists(PrefabDir)) Directory.CreateDirectory(PrefabDir);

            // 1. Load Slices
            Sprite[] walkSprites = LoadSpritesSorted($"{SpriteDir}/Grape Walk Sheet.png");
            Sprite[] attackSprites = LoadSpritesSorted($"{SpriteDir}/Grape Attack Sheet.png");
            Sprite[] shadowSprites = LoadSpritesSorted($"{SpriteDir}/Shadows_Sheet.png");
            Sprite shadowSprite = shadowSprites.FirstOrDefault(s => s.name == "Shadows_Sheet_0") ?? shadowSprites.FirstOrDefault();
            Sprite projectileSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/Grape Projectile.png");
            Sprite splatterSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/Grape Projectile Splatter.png");

            if (walkSprites.Length == 0 || attackSprites.Length == 0)
            {
                Debug.LogError("[GrapeSetup] Failed to load Walk or Attack sprites!");
                return;
            }

            // 2. Build Animation Clips
            Debug.Log("[GrapeSetup] Creating Animation Clips...");
            AnimationClip walkClip = CreateClip("Grape_Walk", walkSprites, 8f, true, null);
            AnimationClip idleClip = CreateClip("Grape_Idle", walkSprites, 4f, true, null);

            // Frame 3 of 6 frames (index 3) at 10 fps -> time = 0.3s
            AnimationEvent attackEvent = new AnimationEvent
            {
                time = 3f / 10f,
                functionName = "SpawnProjectileAnimEvent"
            };
            AnimationClip attackClip = CreateClip("Grape_Attack", attackSprites, 10f, false, attackEvent);

            // 3. Build Animator Controller
            Debug.Log("[GrapeSetup] Creating Animator Controller...");
            AnimatorController controller = CreateGrapeAnimatorController(idleClip, walkClip, attackClip);

            // 4. Create GrapeShadow Prefab
            Debug.Log("[GrapeSetup] Creating GrapeShadow Prefab...");
            GameObject shadowPrefab = SetupShadowPrefab(shadowSprite);

            // 5. Create GrapeSplatter Prefab
            Debug.Log("[GrapeSetup] Creating GrapeSplatter Prefab...");
            GameObject splatterPrefab = SetupSplatterPrefab(splatterSprite);

            // 6. Create GrapeProjectile Prefab
            Debug.Log("[GrapeSetup] Creating GrapeProjectile Prefab...");
            GameObject projectilePrefab = SetupProjectilePrefab(projectileSprite, shadowPrefab, splatterPrefab);

            // 7. Create Grape Prefab
            Debug.Log("[GrapeSetup] Creating Grape Prefab...");
            GameObject grapePrefab = SetupGrapePrefab(walkSprites[0], shadowSprite, controller, projectilePrefab);

            // 8. Place Grape Enemies in Active Scene (SampleScene)
            Debug.Log("[GrapeSetup] Spawning Grape in Scene...");
            SpawnGrapeInScene(grapePrefab);

            AssetDatabase.SaveAssets();
            Debug.Log("[GrapeSetup] Setup completed successfully!");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GrapeSetup] Exception during setup: {ex}");
        }
    }

    private static Sprite[] LoadSpritesSorted(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<Sprite>()
            .OrderBy(s => s.name, new NaturalSortComparer())
            .ToArray();
    }

    private static AnimationClip CreateClip(string clipName, Sprite[] sprites, float frameRate, bool loop, AnimationEvent animEvent)
    {
        string clipPath = $"{AnimDir}/{clipName}.anim";
        AnimationClip clip = new AnimationClip { frameRate = frameRate };

        EditorCurveBinding binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Length];
        float frameDuration = 1f / frameRate;

        for (int i = 0; i < sprites.Length; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i * frameDuration,
                value = sprites[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (animEvent != null)
        {
            AnimationUtility.SetAnimationEvents(clip, new AnimationEvent[] { animEvent });
        }

        AssetDatabase.CreateAsset(clip, clipPath);
        return clip;
    }

    private static AnimatorController CreateGrapeAnimatorController(AnimationClip idle, AnimationClip walk, AnimationClip attack)
    {
        string controllerPath = $"{AnimDir}/Grape.controller";
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        controller.AddParameter("isWalking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState idleState = sm.AddState("Idle");
        idleState.motion = idle;

        AnimatorState walkState = sm.AddState("Walk");
        walkState.motion = walk;

        AnimatorState attackState = sm.AddState("Attack");
        attackState.motion = attack;

        sm.defaultState = idleState;

        // Idle <-> Walk
        var toWalk = idleState.AddTransition(walkState);
        toWalk.AddCondition(AnimatorConditionMode.If, 0, "isWalking");
        toWalk.hasExitTime = false;
        toWalk.duration = 0f;

        var toIdle = walkState.AddTransition(idleState);
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "isWalking");
        toIdle.hasExitTime = false;
        toIdle.duration = 0f;

        // AnyState -> Attack
        var anyToAttack = sm.AddAnyStateTransition(attackState);
        anyToAttack.AddCondition(AnimatorConditionMode.If, 0, "Attack");
        anyToAttack.hasExitTime = false;
        anyToAttack.duration = 0f;

        var attackToIdle = attackState.AddTransition(idleState);
        attackToIdle.hasExitTime = true;
        attackToIdle.exitTime = 1f;
        attackToIdle.duration = 0f;

        return controller;
    }

    private static GameObject SetupShadowPrefab(Sprite shadowSprite)
    {
        string path = $"{PrefabDir}/GrapeShadow.prefab";
        GameObject go = new GameObject("GrapeShadow");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = shadowSprite;
        sr.color = new Color(0, 0, 0, 0.45f);
        sr.sortingOrder = 1;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject SetupSplatterPrefab(Sprite splatterSprite)
    {
        string path = $"{PrefabDir}/GrapeSplatter.prefab";
        GameObject go = new GameObject("GrapeSplatter");

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = splatterSprite;
        sr.sortingOrder = 2;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.35f;

        SpriteFade fade = go.AddComponent<SpriteFade>();
        SerializedObject fadeSo = new SerializedObject(fade);
        fadeSo.FindProperty("fadeTime").floatValue = 0.5f;
        fadeSo.ApplyModifiedProperties();

        go.AddComponent<GrapeLandSplatter>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject SetupProjectilePrefab(Sprite projSprite, GameObject shadowPrefab, GameObject splatterPrefab)
    {
        string path = $"{PrefabDir}/GrapeProjectile.prefab";
        GameObject go = new GameObject("GrapeProjectile");

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = projSprite;
        sr.sortingOrder = 10;

        GrapeProjectile gp = go.AddComponent<GrapeProjectile>();
        SerializedObject gpSo = new SerializedObject(gp);
        gpSo.FindProperty("duration").floatValue = 1.0f;
        gpSo.FindProperty("heightY").floatValue = 3.0f;
        gpSo.FindProperty("grapeProjectileShadow").objectReferenceValue = shadowPrefab;
        gpSo.FindProperty("splatterPrefab").objectReferenceValue = splatterPrefab;

        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 0f, 2f, 2f),
            new Keyframe(0.5f, 1f, 0f, 0f),
            new Keyframe(1f, 0f, -2f, -2f)
        );
        gpSo.FindProperty("animCurve").animationCurveValue = curve;
        gpSo.ApplyModifiedProperties();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject SetupGrapePrefab(Sprite defaultSprite, Sprite shadowSprite, RuntimeAnimatorController controller, GameObject projPrefab)
    {
        string path = $"{PrefabDir}/Grape.prefab";
        GameObject go = new GameObject("Grape");

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = defaultSprite;
        sr.sortingOrder = 3;

        Animator anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.linearDamping = 3f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.28f;
        col.offset = new Vector2(0f, -0.05f);

        EnemyHealth eh = go.AddComponent<EnemyHealth>();
        SerializedObject ehSo = new SerializedObject(eh);
        ehSo.FindProperty("maxHealth").intValue = 4;
        ehSo.FindProperty("knockbackThrust").floatValue = 10f;
        ehSo.ApplyModifiedProperties();

        Knockback kb = go.AddComponent<Knockback>();
        SerializedObject kbSo = new SerializedObject(kb);
        kbSo.FindProperty("knockBackTime").floatValue = 0.2f;
        kbSo.ApplyModifiedProperties();

        go.AddComponent<Flash>();

        EnemyPathfinding pathfinding = go.AddComponent<EnemyPathfinding>();
        SerializedObject pathSo = new SerializedObject(pathfinding);
        pathSo.FindProperty("moveSpeed").floatValue = 1.8f;
        pathSo.ApplyModifiedProperties();

        EnemyAI ai = go.AddComponent<EnemyAI>();
        SerializedObject aiSo = new SerializedObject(ai);
        aiSo.FindProperty("detectionRange").floatValue = 6.5f;
        aiSo.FindProperty("attackRange").floatValue = 5.0f;
        aiSo.FindProperty("attackCooldown").floatValue = 2.2f;
        aiSo.FindProperty("roamChangeInterval").floatValue = 2.5f;
        aiSo.ApplyModifiedProperties();

        PickupSpawner spawner = go.AddComponent<PickupSpawner>();
        SerializedObject spawnerSo = new SerializedObject(spawner);
        GameObject goldCoin = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gold Coin.prefab");
        GameObject heartPickup = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pickups/HeartPickup.prefab");
        spawnerSo.FindProperty("goldCoinPrefab").objectReferenceValue = goldCoin;
        spawnerSo.FindProperty("heartPickupPrefab").objectReferenceValue = heartPickup;
        spawnerSo.ApplyModifiedProperties();

        Grape grape = go.AddComponent<Grape>();
        SerializedObject grapeSo = new SerializedObject(grape);
        grapeSo.FindProperty("grapeProjectilePrefab").objectReferenceValue = projPrefab;
        grapeSo.ApplyModifiedProperties();

        // Shadow child
        GameObject shadowGo = new GameObject("Shadow");
        shadowGo.transform.SetParent(go.transform);
        shadowGo.transform.localPosition = new Vector3(0f, -0.28f, 0f);
        SpriteRenderer shadowSr = shadowGo.AddComponent<SpriteRenderer>();
        shadowSr.sprite = shadowSprite;
        shadowSr.color = new Color(0, 0, 0, 0.45f);
        shadowSr.sortingOrder = 1;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    private static void SpawnGrapeInScene(GameObject prefab)
    {
        if (prefab == null) return;

        GameObject enemiesParent = GameObject.Find("Enemies");
        if (enemiesParent == null)
        {
            enemiesParent = new GameObject("Enemies");
            Undo.RegisterCreatedObjectUndo(enemiesParent, "Create Enemies Container");
        }

        // Clean up any existing Grape enemies across the scene
        var existingGrapes = UnityEngine.Object.FindObjectsByType<Grape>(FindObjectsSortMode.None);
        foreach (var g in existingGrapes)
        {
            Undo.DestroyObjectImmediate(g.gameObject);
        }

        // Place 2 Grapes in direct combat view near player (Player is at 0, 0)
        Vector3[] spawnPositions = new Vector3[]
        {
            new Vector3(1.2f, 0f, 0f),   // Right in front of Player on path
            new Vector3(-1.5f, 0.5f, 0f)  // Left of Player
        };

        for (int i = 0; i < spawnPositions.Length; i++)
        {
            GameObject grapeInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, enemiesParent.transform);
            grapeInstance.name = $"Grape_{i + 1}";
            grapeInstance.transform.position = spawnPositions[i];
            Undo.RegisterCreatedObjectUndo(grapeInstance, $"Spawn Grape {i + 1}");
            Debug.Log($"[GrapeSetup] Spawned {grapeInstance.name} at {grapeInstance.transform.position} under {enemiesParent.name}");
        }

        var activeScene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
    }

    private class NaturalSortComparer : IComparer<string>
    {
        public int Compare(string x, string y)
        {
            if (x == null || y == null) return 0;
            return Regex.Replace(x, @"\d+", m => m.Value.PadLeft(10, '0'))
                .CompareTo(Regex.Replace(y, @"\d+", m => m.Value.PadLeft(10, '0')));
        }
    }
}
