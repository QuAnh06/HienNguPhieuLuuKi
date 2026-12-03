using System.Collections;
using UnityEngine;

public class GrapeProjectile : MonoBehaviour
{
    [SerializeField] private float duration = 1f;
    [SerializeField] private AnimationCurve animCurve;
    [SerializeField] private float heightY = 3f;
    [SerializeField] private GameObject grapeProjectileShadow;
    [SerializeField] private GameObject splatterPrefab;

    private void Start()
    {
        if (animCurve == null || animCurve.length == 0)
        {
            animCurve = new AnimationCurve(
                new Keyframe(0f, 0f, 2f, 2f),
                new Keyframe(0.5f, 1f, 0f, 0f),
                new Keyframe(1f, 0f, -2f, -2f)
            );
        }

        Vector3 targetPos = transform.position + Vector3.down * 3f;
        if (PlayerController.Instance != null)
        {
            targetPos = PlayerController.Instance.transform.position;
        }

        GameObject shadow = null;
        if (grapeProjectileShadow != null)
        {
            shadow = Instantiate(grapeProjectileShadow, transform.position + new Vector3(0, -0.3f, 0), Quaternion.identity);
            StartCoroutine(MoveShadowRoutine(shadow, shadow.transform.position, targetPos));
        }

        StartCoroutine(ProjectileCurveRoutine(transform.position, targetPos, shadow));
    }

    private IEnumerator ProjectileCurveRoutine(Vector3 startPos, Vector3 endPos, GameObject shadow)
    {
        float timePassed = 0f;
        while (timePassed < duration)
        {
            timePassed += Time.deltaTime;
            float linearT = Mathf.Clamp01(timePassed / duration);
            float heightT = animCurve.Evaluate(linearT);
            float height = Mathf.Lerp(0f, heightY, heightT);

            transform.position = Vector2.Lerp(startPos, endPos, linearT) + new Vector2(0f, height);
            yield return null;
        }

        if (shadow != null) Destroy(shadow);
        if (splatterPrefab != null)
        {
            Instantiate(splatterPrefab, endPos, Quaternion.identity);
            Debug.Log($"[GrapeProjectile] Landed at {endPos}, spawned splatter!");
        }

        Destroy(gameObject);
    }

    private IEnumerator MoveShadowRoutine(GameObject shadow, Vector3 startPos, Vector3 endPos)
    {
        float timePassed = 0f;
        while (timePassed < duration)
        {
            timePassed += Time.deltaTime;
            float linearT = Mathf.Clamp01(timePassed / duration);
            if (shadow != null)
            {
                shadow.transform.position = Vector2.Lerp(startPos, endPos, linearT);
            }
            yield return null;
        }
    }
}
