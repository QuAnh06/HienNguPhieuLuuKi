using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Persists defeated enemies per scene and portal-arrival spawn state across scene transitions
/// so two-way portal travel between Map 2 (MainMenu) and Map 1 (final1) skips the intro menu,
/// places the player safely beside the destination portal, and remembers cleared enemies.
/// Automatically resets on fresh launches or Return-to-MainMenu / Restart (non-portal loads).
/// </summary>
public class CampaignProgressManager : MonoBehaviour
{
    private static CampaignProgressManager instance;
    private static readonly Dictionary<string, HashSet<string>> defeatedByScene = new Dictionary<string, HashSet<string>>();
    private static readonly Dictionary<string, HashSet<string>> brokenPropsByScene = new Dictionary<string, HashSet<string>>();

    private static bool pendingPortalArrival = false;
    private static string pendingArrivalScene = "";
    private static Vector3 pendingSpawnPosition = Vector3.zero;
    private static bool skipStartMenuOnNextLoad = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticStateOnEnterPlayMode()
    {
        instance = null;
        ResetAllProgress();
    }

    public static void EnsureInitialized()
    {
        if (instance != null) return;
        instance = FindAnyObjectByType<CampaignProgressManager>();
        if (instance == null)
        {
            GameObject go = new GameObject("[CampaignProgressManager]");
            instance = go.AddComponent<CampaignProgressManager>();
        }
    }

    public static void PreparePortalTravel(string targetSceneName, Vector3 arrivalSpawnPos)
    {
        EnsureInitialized();
        pendingPortalArrival = true;
        pendingArrivalScene = targetSceneName;
        pendingSpawnPosition = arrivalSpawnPos;
        skipStartMenuOnNextLoad = true;
    }

    public static bool ShouldSkipStartMenu()
    {
        return skipStartMenuOnNextLoad;
    }

    public static void MarkPropBroken(string sceneName, string propName)
    {
        if (string.IsNullOrEmpty(sceneName) || string.IsNullOrEmpty(propName)) return;
        EnsureInitialized();
        if (!brokenPropsByScene.TryGetValue(sceneName, out HashSet<string> set))
        {
            set = new HashSet<string>();
            brokenPropsByScene[sceneName] = set;
        }
        set.Add(propName);
    }

    public static void ResetAllProgress()
    {
        defeatedByScene.Clear();
        brokenPropsByScene.Clear();
        pendingPortalArrival = false;
        pendingArrivalScene = "";
        skipStartMenuOnNextLoad = false;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnemyHealth.OnAnyEnemyDied += OnAnyEnemyDied;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            EnemyHealth.OnAnyEnemyDied -= OnAnyEnemyDied;
            instance = null;
        }
    }

    private void OnAnyEnemyDied()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (!defeatedByScene.TryGetValue(sceneName, out HashSet<string> set))
        {
            set = new HashSet<string>();
            defeatedByScene[sceneName] = set;
        }

        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include);
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null && enemies[i].IsDead)
            {
                set.Add(enemies[i].gameObject.name);
            }
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;

        bool isExpectedPortalArrival = pendingPortalArrival && scene.name == pendingArrivalScene;
        if (!isExpectedPortalArrival)
        {
            // Non-portal load (Restart / Exit to MainMenu / fresh play) -> reset campaign cleanly
            ResetAllProgress();
            return;
        }

        // Apply arrival spawn position safely next to destination portal
        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            player.transform.position = pendingSpawnPosition;
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }

        // Remove enemies already defeated in this scene during this run
        if (defeatedByScene.TryGetValue(scene.name, out HashSet<string> defeatedSet) && defeatedSet.Count > 0)
        {
            EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null && defeatedSet.Contains(enemies[i].gameObject.name))
                {
                    enemies[i].gameObject.SetActive(false);
                    Destroy(enemies[i].gameObject);
                }
            }
        }

        // Remove barrels, crates, and chests already broken in this scene during this run
        if (brokenPropsByScene.TryGetValue(scene.name, out HashSet<string> brokenSet) && brokenSet.Count > 0)
        {
            BreakableLootProp[] props = FindObjectsByType<BreakableLootProp>(FindObjectsInactive.Include);
            for (int i = 0; i < props.Length; i++)
            {
                if (props[i] != null && brokenSet.Contains(props[i].gameObject.name))
                {
                    props[i].gameObject.SetActive(false);
                    Destroy(props[i].gameObject);
                }
            }
        }

        pendingPortalArrival = false;
        pendingArrivalScene = "";
    }
}
