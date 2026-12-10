using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Non-invasive audio bridge attached to Player in campaign scenes (MainMenu & final1).
/// Hooks footsteps, weapon switches, sword/bow/staff attacks, dash, enemy hits/deaths,
/// player hurt/heal, and gold pickups without modifying any shared team scripts.
/// </summary>
public class PlayerAudioBridge : MonoBehaviour
{
    [SerializeField] private float footstepInterval = 0.28f;

    private PlayerController playerController;
    private PlayerHealth playerHealth;
    private EconomyManager economyManager;
    private SpriteRenderer slashRenderer;

    private int lastPlayerHp = -1;
    private int lastGold = -1;
    private MonoBehaviour lastEquippedWeapon;
    private bool weaponInitialized = false;
    private bool wasSlashing = false;
    private float footstepTimer = 0f;
    private float nextDashSfxTime = 0f;

    private readonly Dictionary<EntityId, int> enemyHpTracker = new Dictionary<EntityId, int>();
    private readonly HashSet<EntityId> knownPlayerProjectiles = new HashSet<EntityId>();
    private readonly HashSet<EntityId> knownLasers = new HashSet<EntityId>();
    private float enemyScanTimer = 0f;

    private void Start()
    {
        playerController = GetComponent<PlayerController>();
        playerHealth = GetComponent<PlayerHealth>();

        Transform slashTf = transform.Find("SlashEffect");
        if (slashTf != null) slashRenderer = slashTf.GetComponent<SpriteRenderer>();

        if (playerHealth != null)
        {
            lastPlayerHp = playerHealth.CurrentHealth;
            playerHealth.OnHealthChanged += OnPlayerHealthChanged;
            playerHealth.OnPlayerDied += OnPlayerDied;
        }

        economyManager = FindAnyObjectByType<EconomyManager>();
        if (economyManager != null)
        {
            lastGold = economyManager.CurrentGold;
            economyManager.OnGoldChanged += OnGoldChanged;
        }

        EnemyHealth.OnAnyEnemyDied += OnAnyEnemyDied;
        RefreshEnemyHealthMap();
    }

    private void OnDestroy()
    {
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged -= OnPlayerHealthChanged;
            playerHealth.OnPlayerDied -= OnPlayerDied;
        }

        if (economyManager != null)
        {
            economyManager.OnGoldChanged -= OnGoldChanged;
        }

        EnemyHealth.OnAnyEnemyDied -= OnAnyEnemyDied;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || CampaignAudioManager.Instance == null) return;

        UpdateFootsteps();
        UpdateWeaponSwitch();
        UpdateSwordAndDash();
        UpdateRangedWeapons();
        UpdateEnemyDamageCues();
    }

    private void UpdateFootsteps()
    {
        if (playerController == null || !playerController.enabled) return;
        if (playerController.CurrentMovement.sqrMagnitude > 0.04f)
        {
            footstepTimer -= Time.deltaTime;
            if (footstepTimer <= 0f)
            {
                CampaignAudioManager.Instance.PlayFootstep();
                footstepTimer = footstepInterval;
            }
        }
        else
        {
            footstepTimer = 0.06f;
        }
    }

    private void UpdateWeaponSwitch()
    {
        if (ActiveWeapon.Instance == null) return;
        MonoBehaviour current = ActiveWeapon.Instance.CurrentActiveWeapon;
        if (!weaponInitialized)
        {
            if (current != null)
            {
                lastEquippedWeapon = current;
                weaponInitialized = true;
            }
            return;
        }

        if (current != null && current != lastEquippedWeapon)
        {
            lastEquippedWeapon = current;
            CampaignAudioManager.Instance.PlayWeaponSwitch();
        }
    }

    private void UpdateSwordAndDash()
    {
        if (slashRenderer != null)
        {
            bool nowSlashing = slashRenderer.enabled;
            if (nowSlashing && !wasSlashing)
            {
                CampaignAudioManager.Instance.PlaySwordSwing();
            }
            wasSlashing = nowSlashing;
        }

        bool dashPressed = (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            || (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame);
        if (dashPressed && Time.time >= nextDashSfxTime && playerController != null && playerController.enabled)
        {
            nextDashSfxTime = Time.time + 0.65f;
            CampaignAudioManager.Instance.PlayDash();
        }
    }

    private void UpdateRangedWeapons()
    {
        if (ActiveWeapon.Instance == null) return;
        MonoBehaviour active = ActiveWeapon.Instance.CurrentActiveWeapon;
        if (active is Bow)
        {
            Projectile[] projs = FindObjectsByType<Projectile>(FindObjectsInactive.Exclude);
            for (int i = 0; i < projs.Length; i++)
            {
                Projectile p = projs[i];
                if (p == null) continue;
                EntityId id = p.GetEntityId();
                if (!knownPlayerProjectiles.Add(id)) continue;
                // Only play bow shot for player arrows spawned near the player (not enemy bullets)
                if (Vector2.SqrMagnitude((Vector2)p.transform.position - (Vector2)transform.position) < 3.5f)
                {
                    CampaignAudioManager.Instance.PlayBowShoot();
                }
            }
        }
        else if (active is Staff)
        {
            MagicLaser[] lasers = FindObjectsByType<MagicLaser>(FindObjectsInactive.Exclude);
            for (int i = 0; i < lasers.Length; i++)
            {
                MagicLaser l = lasers[i];
                if (l == null) continue;
                if (knownLasers.Add(l.GetEntityId()))
                {
                    CampaignAudioManager.Instance.PlayStaffLaser();
                }
            }
        }
    }

    private void UpdateEnemyDamageCues()
    {
        enemyScanTimer -= Time.deltaTime;
        if (enemyScanTimer > 0f) return;
        enemyScanTimer = 0.05f;

        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude);
        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyHealth e = enemies[i];
            if (e == null) continue;
            EntityId id = e.GetEntityId();
            int hp = e.CurrentHealth;
            if (enemyHpTracker.TryGetValue(id, out int prevHp))
            {
                if (hp < prevHp && hp > 0)
                {
                    CampaignAudioManager.Instance.PlayEnemyHit();
                }
            }
            enemyHpTracker[id] = hp;
        }
    }

    private void RefreshEnemyHealthMap()
    {
        enemyHpTracker.Clear();
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include);
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null) enemyHpTracker[enemies[i].GetEntityId()] = enemies[i].CurrentHealth;
        }
    }

    private void OnPlayerHealthChanged(int newHp, int maxHp)
    {
        if (lastPlayerHp < 0)
        {
            lastPlayerHp = newHp;
            return;
        }

        if (newHp < lastPlayerHp && newHp > 0)
        {
            CampaignAudioManager.Instance?.PlayPlayerHurt();
        }
        else if (newHp > lastPlayerHp)
        {
            CampaignAudioManager.Instance?.PlayHeartPickup();
        }
        lastPlayerHp = newHp;
    }

    private void OnPlayerDied()
    {
        CampaignAudioManager.Instance?.PlayPlayerDie();
    }

    private void OnGoldChanged(int newGold)
    {
        if (lastGold >= 0 && newGold > lastGold)
        {
            CampaignAudioManager.Instance?.PlayCoinPickup();
        }
        lastGold = newGold;
    }

    private void OnAnyEnemyDied()
    {
        if (CampaignAudioManager.Instance == null) return;
        bool isSlime = false;
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include);
        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyHealth e = enemies[i];
            if (e != null && e.IsDead && enemyHpTracker.TryGetValue(e.GetEntityId(), out int prev) && prev > 0)
            {
                enemyHpTracker[e.GetEntityId()] = 0;
                if (e.gameObject.name.IndexOf("Slime", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    isSlime = true;
                }
                break;
            }
        }
        CampaignAudioManager.Instance.PlayEnemyDie(isSlime);
    }
}
