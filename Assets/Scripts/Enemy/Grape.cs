using UnityEngine;

public class Grape : MonoBehaviour, IEnemy
{
    [SerializeField] private GameObject grapeProjectilePrefab;
    [SerializeField] private Transform projectileSpawnPoint;

    private Animator animator;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Attack()
    {
        if (animator != null) animator.SetTrigger("Attack");

        if (PlayerController.Instance != null && spriteRenderer != null)
        {
            spriteRenderer.flipX = (transform.position.x > PlayerController.Instance.transform.position.x);
        }
    }

    // Called from Animation Event at frame 3 of Grape_Attack.anim
    public void SpawnProjectileAnimEvent()
    {
        if (grapeProjectilePrefab == null) return;
        Vector3 spawnPos = projectileSpawnPoint != null ? projectileSpawnPoint.position : transform.position;
        Instantiate(grapeProjectilePrefab, spawnPos, Quaternion.identity);
        Debug.Log($"[Grape] Spawned projectile at {spawnPos}");
    }
}
