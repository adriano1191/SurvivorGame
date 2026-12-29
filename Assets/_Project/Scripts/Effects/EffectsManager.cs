using UnityEngine;

public class EffectsManager : MonoBehaviour
{
    public static EffectsManager Instance { get; private set; }

    [Header("Prefaby")]
    [SerializeField] private PooledParticle deathBurstPrefab;
    [SerializeField] private DamageNumber damageNumberPrefab;

    [Header("Ustawienia")]
    [SerializeField] private bool showDamageNumbers = true;
    [SerializeField] private float damageNumberSpread = 0.3f;
    [SerializeField] private int prewarm = 20;

    private ObjectPool<PooledParticle> burstPool;
    private ObjectPool<DamageNumber> numberPool;

    private void Awake()
    {
        Instance = this;

        Transform parent = new GameObject("Pool_Effects").transform;
        if (deathBurstPrefab != null) burstPool = new ObjectPool<PooledParticle>(deathBurstPrefab, prewarm, parent);
        if (damageNumberPrefab != null) numberPool = new ObjectPool<DamageNumber>(damageNumberPrefab, prewarm, parent);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void PlayDeathBurst(Vector3 position, Color color)
    {
        if (burstPool == null) return;
        PooledParticle effect = burstPool.Get(position, Quaternion.identity);
        effect.Play(color, burstPool.Release);
    }

    public void ShowDamageNumber(Vector3 position, float amount)
    {
        if (!showDamageNumbers || numberPool == null) return;

        // Lekkie losowe przesunięcie, żeby liczby z kilku trafień nie nakładały się idealnie.
        Vector3 offset = (Vector3)(Random.insideUnitCircle * damageNumberSpread) + Vector3.up * 0.5f;
        DamageNumber number = numberPool.Get(position + offset, Quaternion.identity);
        number.Show(amount, numberPool.Release);
    }
}