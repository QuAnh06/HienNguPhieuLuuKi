using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Animates the 6 flame frames from Assets/Sprites/Vegetation/Torche.png
/// and softly flickers its warm Point Light2D to illuminate gloomy Map 1.
/// </summary>
public class AnimatedTorch : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Light2D torchLight;
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 9.5f;
    [SerializeField] private float flickerAmount = 0.14f;
    [SerializeField] private float flickerSpeed = 6.5f;

    private float baseIntensity = 1.45f;
    private float phaseOffset;
    private int currentFrame;
    private float frameTimer;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (torchLight == null) torchLight = GetComponentInChildren<Light2D>();
        if (torchLight != null) baseIntensity = torchLight.intensity;

        phaseOffset = Random.Range(0f, 100f);
        if (frames != null && frames.Length > 0)
        {
            currentFrame = Random.Range(0, frames.Length);
            if (spriteRenderer != null) spriteRenderer.sprite = frames[currentFrame];
        }
    }

    private void Update()
    {
        if (frames != null && frames.Length > 1 && spriteRenderer != null)
        {
            frameTimer += Time.deltaTime;
            float interval = 1f / Mathf.Max(1f, framesPerSecond);
            if (frameTimer >= interval)
            {
                frameTimer -= interval;
                currentFrame = (currentFrame + 1) % frames.Length;
                spriteRenderer.sprite = frames[currentFrame];
            }
        }

        if (torchLight != null)
        {
            float n = Mathf.Sin((Time.time + phaseOffset) * flickerSpeed) * 0.6f
                    + Mathf.Sin((Time.time + phaseOffset) * flickerSpeed * 2.13f) * 0.4f;
            torchLight.intensity = baseIntensity * (1f + n * flickerAmount);
        }
    }
}
