using UnityEngine;

public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance { get; private set; }

    private Vector3 basePosition;
    private float timer;
    private float duration;
    private float strength;

    private void Awake()
    {
        Instance = this;
        basePosition = transform.localPosition;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Shake(float newStrength, float newDuration)
    {
        // Silniejszy wstrząs wygrywa, słabszy nie skraca trwającego.
        float remaining = timer > 0f ? strength * (timer / duration) : 0f;
        if (newStrength < remaining) return;

        strength = newStrength;
        duration = newDuration;
        timer = newDuration;
    }

    private void LateUpdate()
    {
        if (timer <= 0f || Time.timeScale == 0f)
        {
            transform.localPosition = basePosition;
            return;
        }

        timer -= Time.deltaTime;
        float current = strength * Mathf.Clamp01(timer / duration);
        transform.localPosition = basePosition + (Vector3)(Random.insideUnitCircle * current);
    }
}