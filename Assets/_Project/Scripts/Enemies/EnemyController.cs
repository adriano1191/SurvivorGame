using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(StatSheet))]
public class EnemyController : MonoBehaviour, IPoolable
{
    [Tooltip("Używane tylko przez wroga postawionego ręcznie na scenie. Spawner podaje dane sam.")]
    [SerializeField] private EnemyData data;
    [SerializeField] private float damageCooldown = 0.75f;

    private Rigidbody2D rb;
    private Health health;
    private StatSheet stats;
    private Transform target;
    private float lastDamageTime = -999f;
    private bool initialized;
    private Action<EnemyController> onDied;

    public EnemyData Data => data;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        stats = GetComponent<StatSheet>();
        health.OnDied += HandleDied;
    }

    private void OnDestroy()
    {
        health.OnDied -= HandleDied;
    }

    private void Start()
    {
        // Wróg postawiony ręcznie na scenie: nikt go nie zainicjował, więc robi to sam.
        if (!initialized)
        {
            Transform player = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
            Initialize(data, player, 1f, 1f, null);
        }
    }

    public void Initialize(EnemyData newData, Transform newTarget, float healthMultiplier, float damageMultiplier, Action<EnemyController> onDiedCallback)
    {
        data = newData;
        target = newTarget;
        onDied = onDiedCallback;
        initialized = true;

        if (data == null)
        {
            Debug.LogWarning($"{name}: brak EnemyData.");
            return;
        }

        stats.SetBaseMaxHealth(data.maxHealth);
        stats.SetBaseMoveSpeed(data.moveSpeed);

        // Wzmocnienie z rundy nakładamy jako modyfikatory, tym samym mechanizmem co przedmioty.
        if (!Mathf.Approximately(healthMultiplier, 1f))
            stats.MaxHealth.AddModifier(new StatModifier(healthMultiplier - 1f, ModifierType.PercentAdd, this));

        if (!Mathf.Approximately(damageMultiplier, 1f))
            stats.DamagePercent.AddModifier(new StatModifier(damageMultiplier - 1f, ModifierType.Flat, this));

        health.SetMaxHealth(stats.MaxHealth.Value, keepRatio: false);
        health.ResetHealth();
    }

    private void FixedUpdate()
    {
        if (target == null) return;

        Vector2 direction = (target.position - transform.position).normalized;
        rb.linearVelocity = direction * stats.MoveSpeed.Value;
    }

    private void OnCollisionStay2D(Collision2D collision) => TryDealContactDamage(collision.collider);
    private void OnTriggerStay2D(Collider2D other) => TryDealContactDamage(other);

    private void TryDealContactDamage(Collider2D other)
    {
        if (data == null) return;
        if (!other.CompareTag("Player")) return;
        if (Time.time - lastDamageTime < damageCooldown) return;

        if (other.TryGetComponent<Health>(out var playerHealth))
        {
            float damage = data.contactDamage * (1f + stats.DamagePercent.Value);
            playerHealth.TakeDamage(damage);
            lastDamageTime = Time.time;
        }
    }

    private void HandleDied()
    {
        if (onDied != null) onDied(this); // wróg ze spawnera: spawner decyduje (zwrot do puli)
        else Destroy(gameObject);         // wróg postawiony ręcznie: po prostu znika
    }

    public void OnSpawned()
    {
        lastDamageTime = -999f;
    }

    public void OnDespawned()
    {
        rb.linearVelocity = Vector2.zero;
        stats.ClearAllModifiers();
        onDied = null;
        target = null;
    }
}