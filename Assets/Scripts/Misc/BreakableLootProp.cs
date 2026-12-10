using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Attached to Barrels, Crates, and Chests inside BarrelsAndCrates.
/// Implements IDamageable so all 3 player weapons (Sword MeleeHitbox, Bow Projectile, Staff MagicLaser)
/// can hit and smash the container, spawning Gold Coin pickups and a pixel wood-splinter burst.
/// </summary>
public class BreakableLootProp : MonoBehaviour, IDamageable
{
    [Header("Durability")]
    [SerializeField] private int maxHealth = 1;

    [Header("Gold Drop Settings")]
    [SerializeField] private GameObject goldCoinPrefab;
    [Range(0f, 1f)]
    [SerializeField] private float dropChance = 1f;
    [SerializeField] private int minCoins = 1;
    [SerializeField] private int maxCoins = 1;
    [SerializeField] private int minGoldPerCoin = 1;
    [SerializeField] private int maxGoldPerCoin = 2;

    [Header("Break Visuals")]
    [SerializeField] private Color splinterColor = new Color(0.58f, 0.36f, 0.18f, 1f);
    [SerializeField] private int splinterCount = 7;

    private int currentHealth;
    private bool isBroken = false;
    private float lastHitTime = -10f;
    private SpriteRenderer sr;
    private Collider2D col;
    private Vector3 originalPos;
    private Color originalColor = Color.white;
    private static Sprite cachedPixelSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticStateOnEnterPlayMode()
    {
        cachedPixelSprite = null;
    }

    private void Awake()
    {
        currentHealth = Mathf.Max(1, maxHealth);
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        originalPos = transform.position;
        if (sr != null) originalColor = sr.color;

        // Ensure a Kinematic Rigidbody2D exists so trigger-only weapons without Rigidbody2D (e.g. MagicLaser)
        // reliably fire OnTriggerStay2D against this container while keeping it immovable.
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
    }

    public void TakeDamage(int amount, Vector2 hitDirection)
    {
        if (isBroken || amount <= 0) return;
        if (Time.time - lastHitTime < 0.05f) return;
        lastHitTime = Time.time;

        currentHealth -= amount;
        if (currentHealth <= 0)
        {
            Break(hitDirection);
        }
        else
        {
            CampaignAudioManager.Instance?.PlayWoodHit();
            StopAllCoroutines();
            StartCoroutine(HitFeedbackRoutine(hitDirection));
        }
    }

    private IEnumerator HitFeedbackRoutine(Vector2 hitDir)
    {
        if (sr != null) sr.color = new Color(1.4f, 1.35f, 1.2f, 1f);

        Vector2 dir = hitDir.sqrMagnitude > 0.001f ? hitDir.normalized : Vector2.right;
        const float dur = 0.14f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / dur;
            float shake = Mathf.Sin(p * Mathf.PI * 3f) * (1f - p) * 0.09f;
            transform.position = originalPos + (Vector3)(dir * shake);
            yield return null;
        }

        transform.position = originalPos;
        if (sr != null) sr.color = originalColor;
    }

    private void Break(Vector2 hitDir)
    {
        if (isBroken) return;
        isBroken = true;

        if (col != null) col.enabled = false;
        CampaignProgressManager.MarkPropBroken(SceneManager.GetActiveScene().name, gameObject.name);
        CampaignAudioManager.Instance?.PlayWoodBreak();

        SpawnWoodSplinters(hitDir);
        DropGoldCoins();

        Destroy(gameObject);
    }

    private void DropGoldCoins()
    {
        if (goldCoinPrefab == null) return;
        if (Random.value > dropChance) return;

        int coinCount = Random.Range(Mathf.Max(1, minCoins), Mathf.Max(minCoins, maxCoins) + 1);
        for (int i = 0; i < coinCount; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(-0.12f, 0.12f), 0f);
            GameObject coin = Instantiate(goldCoinPrefab, transform.position + offset, Quaternion.identity);
            if (coin.TryGetComponent(out Pickup pickup))
            {
                int goldAmount = Random.Range(Mathf.Max(1, minGoldPerCoin), Mathf.Max(minGoldPerCoin, maxGoldPerCoin) + 1);
                pickup.SetAmount(goldAmount);
            }
        }
    }

    private void SpawnWoodSplinters(Vector2 hitDir)
    {
        Sprite pixel = GetPixelSprite();
        int count = Mathf.Clamp(splinterCount, 4, 12);
        int sortOrder = sr != null ? sr.sortingOrder + 5 : 20;
        Vector2 bias = hitDir.sqrMagnitude > 0.001f ? hitDir.normalized * 0.6f : Vector2.zero;

        for (int i = 0; i < count; i++)
        {
            GameObject shard = new GameObject("WoodSplinter");
            shard.transform.position = transform.position + new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(-0.12f, 0.18f), 0f);
            float w = Random.Range(0.08f, 0.18f);
            float h = Random.Range(0.06f, 0.13f);
            shard.transform.localScale = new Vector3(w, h, 1f);

            SpriteRenderer shardSr = shard.AddComponent<SpriteRenderer>();
            shardSr.sprite = pixel;
            float shade = Random.Range(0.75f, 1.18f);
            shardSr.color = new Color(
                Mathf.Clamp01(splinterColor.r * shade),
                Mathf.Clamp01(splinterColor.g * shade),
                Mathf.Clamp01(splinterColor.b * shade),
                1f);
            shardSr.sortingLayerName = "Default";
            shardSr.sortingOrder = sortOrder;

            WoodSplinterPiece piece = shard.AddComponent<WoodSplinterPiece>();
            Vector2 vel = new Vector2(Random.Range(-2.2f, 2.2f), Random.Range(1.2f, 3.2f)) + bias;
            piece.Init(vel, Random.Range(-420f, 420f), Random.Range(0.32f, 0.48f));
        }
    }

    private static Sprite GetPixelSprite()
    {
        if (cachedPixelSprite != null) return cachedPixelSprite;
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color[] cols = { Color.white, Color.white, Color.white, Color.white };
        tex.SetPixels(cols);
        tex.Apply();
        cachedPixelSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        return cachedPixelSprite;
    }
}

/// <summary>Tiny self-destroying flying wood chip spawned when a barrel, crate, or chest breaks.</summary>
public class WoodSplinterPiece : MonoBehaviour
{
    private Vector2 velocity;
    private float spinSpeed;
    private float lifetime;
    private float elapsed;
    private SpriteRenderer sr;
    private Color startColor;

    public void Init(Vector2 vel, float spin, float life)
    {
        velocity = vel;
        spinSpeed = spin;
        lifetime = life;
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) startColor = sr.color;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        velocity.y -= 9.5f * Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

        if (sr != null)
        {
            float alpha = 1f - Mathf.Clamp01((elapsed / lifetime - 0.45f) / 0.55f);
            sr.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
        }
    }
}
