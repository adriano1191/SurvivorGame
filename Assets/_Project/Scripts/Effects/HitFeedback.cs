using UnityEngine;

[RequireComponent(typeof(Health))]
public class HitFeedback : MonoBehaviour
{
    [Header("Wygląd")]
    [Tooltip("Sprite'y, które błyskają. Puste = wszystkie sprite'y w Punch Target.")]
    [SerializeField] private SpriteRenderer[] spriteRenderers;
    [Tooltip("Obiekt, który 'podskakuje'. Puste = ten obiekt.")]
    [SerializeField] private Transform punchTarget;

    [Header("Błysk")]
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private float flashDuration = 0.08f;

    [Header("Podskok")]
    [SerializeField] private float punchAmount = 0.2f;
    [SerializeField] private float punchDuration = 0.12f;

    [Header("Kamera")]
    [SerializeField] private bool shakeCamera = false;
    [SerializeField] private float shakeStrength = 0.15f;
    [SerializeField] private float shakeDuration = 0.15f;

    [Header("Efekty")]
    [SerializeField] private bool spawnDamageNumbers = true;
    [SerializeField] private bool spawnDeathBurst = true;

    [Header("Dźwięk")]
    [SerializeField] private SoundData hitSound;
    [SerializeField] private SoundData deathSound;

    private Health health;
    private Color[] baseColors;
    private Vector3 baseScale;
    private float flashTimer;
    private float punchTimer;

    private void Awake()
    {
        health = GetComponent<Health>();
        if (punchTarget == null) punchTarget = transform;

        if (spriteRenderers == null || spriteRenderers.Length == 0)
            spriteRenderers = punchTarget.GetComponentsInChildren<SpriteRenderer>();

        baseColors = new Color[spriteRenderers.Length];
        for (int i = 0; i < spriteRenderers.Length; i++) baseColors[i] = spriteRenderers[i].color;

        baseScale = punchTarget.localScale;

        health.OnDamaged += HandleDamaged;
        health.OnDied += HandleDied;
    }

    private void OnDestroy()
    {
        health.OnDamaged -= HandleDamaged;
        health.OnDied -= HandleDied;
    }

    private void OnDisable()
    {
        ResetVisuals();
    }

    private void HandleDamaged(float amount)
    {
        flashTimer = flashDuration;
        punchTimer = punchDuration;
        SetColor(flashColor);

        if (shakeCamera && CameraShake.Instance != null)
            CameraShake.Instance.Shake(shakeStrength, shakeDuration);

        if (spawnDamageNumbers && EffectsManager.Instance != null)
            EffectsManager.Instance.ShowDamageNumber(transform.position, amount);

        PlaySound(hitSound);
    }

    private void HandleDied()
    {
        if (spawnDeathBurst && EffectsManager.Instance != null && baseColors.Length > 0)
            EffectsManager.Instance.PlayDeathBurst(transform.position, baseColors[0]);

        PlaySound(deathSound);
    }

    private void Update()
    {
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f) RestoreColors();
        }

        if (punchTimer > 0f)
        {
            punchTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(punchTimer / punchDuration);
            punchTarget.localScale = baseScale * (1f + punchAmount * t);
            if (punchTimer <= 0f) punchTarget.localScale = baseScale;
        }
    }

    private void SetColor(Color color)
    {
        foreach (var sr in spriteRenderers) if (sr != null) sr.color = color;
    }

    private void RestoreColors()
    {
        for (int i = 0; i < spriteRenderers.Length; i++)
            if (spriteRenderers[i] != null) spriteRenderers[i].color = baseColors[i];
    }

    private void ResetVisuals()
    {
        flashTimer = 0f;
        punchTimer = 0f;
        if (baseColors != null) RestoreColors();
        if (punchTarget != null) punchTarget.localScale = baseScale;
    }

    private void PlaySound(SoundData sound)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.Play(sound);
    }
}