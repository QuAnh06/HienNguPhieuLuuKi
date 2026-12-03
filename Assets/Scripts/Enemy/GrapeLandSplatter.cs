using UnityEngine;

public class GrapeLandSplatter : MonoBehaviour
{
    private SpriteFade spriteFade;
    private Collider2D col;

    private void Awake()
    {
        spriteFade = GetComponent<SpriteFade>();
        col = GetComponent<Collider2D>();
    }

    private void Start()
    {
        if (spriteFade != null) StartCoroutine(spriteFade.SlowFadeRoutine());
        Invoke(nameof(DisableCollider), 0.2f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
        if (playerHealth != null)
        {
            Vector2 hitDir = ((Vector2)playerHealth.transform.position - (Vector2)transform.position).normalized;
            playerHealth.TakeDamage(1, hitDir);
            Debug.Log($"[GrapeLandSplatter] Damaged Player! HitDir={hitDir}");
            DisableCollider();
        }
    }

    private void DisableCollider()
    {
        if (col != null) col.enabled = false;
    }
}
