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
    private Collider2D body;
    private Health health;
    private StatSheet stats;
    private Transform target;
    private Rigidbody2D targetBody;
    private float movementSeed;
    private float lastDamageTime = -999f;
    private bool initialized;
    private Action<EnemyController> onDied;
    private Action<EnemyController> onEscaped;
    private SpriteRenderer[] renderers;
    private Rect arena = new(-1000f, -1000f, 2000f, 2000f); // wróg postawiony ręcznie nie zna areny
    private float age;

    private IEnemyProjectileLauncher projectiles;
    private Color[] baseColors;
    private float attackCooldown;
    private float windupLeft;
    private bool windingUp;
    private float dashLeft;
    private Vector2 dashDirection;
    private bool dashHit;
    private SpriteRenderer telegraph; // okrąg ostrzegawczy, tworzony przy pierwszym użyciu
    private float strikeLeft;
    private const float StrikeFlashTime = 0.12f;

    private static readonly Color WindupColor = new(1f, 0.15f, 0.15f);

    private const float BlinkTime = 2f; // tyle przed zniknięciem wróg zaczyna mrugać

    public EnemyData Data => data;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        body = GetComponent<Collider2D>();
        health = GetComponent<Health>();
        stats = GetComponent<StatSheet>();
        health.OnDied += HandleDied;
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].color;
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

    public void Initialize(EnemyData newData, Transform newTarget, float healthMultiplier, float damageMultiplier, Action<EnemyController> onDiedCallback,
                           Action<EnemyController> onEscapedCallback = null, Rect? arenaBounds = null,
                           IEnemyProjectileLauncher projectileLauncher = null)
    {
        data = newData;
        target = newTarget;
        targetBody = newTarget != null ? newTarget.GetComponent<Rigidbody2D>() : null;
        movementSeed = UnityEngine.Random.value;
        onDied = onDiedCallback;
        onEscaped = onEscapedCallback;
        if (arenaBounds.HasValue) arena = arenaBounds.Value;
        age = 0f;
        projectiles = projectileLauncher;
        windingUp = false;
        dashLeft = 0f;
        HideTelegraph();
        // Losowy pierwszy atak, żeby grupa nie strzelała równocześnie.
        if (data != null && data.attack != null) attackCooldown = UnityEngine.Random.Range(1f, 1f + data.attack.cooldown);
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
        if (target == null || data == null) return;
        if (TickLifetime()) return;

        float speed = stats.MoveSpeed.Value * TickAttack();
        if (TickDash()) return; // szarża omija zwykły ruch
        Vector2 targetVelocity = targetBody != null ? targetBody.linearVelocity : Vector2.zero;
        var context = new EnemyMovementContext(body, gameObject.layer, rb.position, target.position,
                                               targetVelocity, speed, movementSeed, arena);
        rb.linearVelocity = EnemyMotor.NextVelocity(data.movement, context, rb.linearVelocity, Time.fixedDeltaTime);
    }

    // Prowadzi fazy ataku. Zwraca mnożnik prędkości ruchu w tej klatce.
    private float TickAttack()
    {
        if (strikeLeft > 0f)
        {
            strikeLeft -= Time.fixedDeltaTime;
            if (strikeLeft <= 0f) HideTelegraph();
        }

        EnemyAttackBehaviour attack = data.attack;
        if (attack == null || dashLeft > 0f) return 1f; // przerwa liczy się dopiero po szarży

        if (!windingUp)
        {
            attackCooldown -= Time.fixedDeltaTime;
            if (attackCooldown > 0f || Vector2.Distance(rb.position, target.position) > attack.range) return 1f;

            windingUp = true;
            windupLeft = attack.windup;
        }

        windupLeft -= Time.fixedDeltaTime;
        if (windupLeft > 0f)
        {
            // Zapowiedź: pulsowanie na czerwono.
            TintTowards(WindupColor, Mathf.PingPong(windupLeft * 6f, 1f));
            // Okrąg ciemnieje w miarę zbliżania się uderzenia.
            ShowTelegraph(attack, Mathf.Lerp(1f, 0.35f, windupLeft / attack.windup));
            return attack.windupSpeedMultiplier;
        }

        windingUp = false;
        attackCooldown = attack.cooldown;
        TintTowards(WindupColor, 0f);
        attack.Execute(new EnemyAttackContext(rb.position, target, 1f + stats.DamagePercent.Value, projectiles));

        if (telegraph != null && telegraph.gameObject.activeSelf)
        {
            telegraph.color = Color.white; // krótki błysk w chwili uderzenia
            strikeLeft = StrikeFlashTime;
        }

        if (attack.DashDuration > 0f)
        {
            dashLeft = attack.DashDuration;
            dashDirection = ((Vector2)target.position - rb.position).normalized;
            dashHit = false;
        }
        return 1f;
    }

    private void ShowTelegraph(EnemyAttackBehaviour attack, float alpha)
    {
        if (attack.TelegraphPrefab == null) return;
        if (telegraph == null) telegraph = Instantiate(attack.TelegraphPrefab, transform);

        telegraph.gameObject.SetActive(true);
        // Dzielimy przez skalę wroga, żeby promień był w jednostkach świata.
        float scale = attack.TelegraphRadius / transform.lossyScale.x;
        telegraph.transform.localScale = new Vector3(scale, scale, 1f);

        Color color = attack.TelegraphPrefab.color;
        color.a *= alpha;
        telegraph.color = color;
    }

    private void HideTelegraph()
    {
        strikeLeft = 0f;
        if (telegraph != null) telegraph.gameObject.SetActive(false);
    }

    // Zwraca true, gdy w tej klatce ruchem rządzi szarża.
    private bool TickDash()
    {
        if (dashLeft <= 0f) return false;

        dashLeft -= Time.fixedDeltaTime;
        // Po szarży wróg staje, żeby nie sunął dalej z rozpędu.
        rb.linearVelocity = dashLeft > 0f ? dashDirection * data.attack.DashSpeed : Vector2.zero;
        return true;
    }

    private void TintTowards(Color color, float amount)
    {
        for (int i = 0; i < renderers.Length; i++) renderers[i].color = Color.Lerp(baseColors[i], color, amount);
    }

    // Zwraca true, gdy wróg właśnie zniknął.
    private bool TickLifetime()
    {
        if (data.lifetime <= 0f) return false;

        age += Time.fixedDeltaTime;
        float left = data.lifetime - age;

        if (left <= 0f)
        {
            if (onEscaped != null) onEscaped(this);
            else Destroy(gameObject);
            return true;
        }

        if (left < BlinkTime) SetVisible(Mathf.Repeat(left, 0.25f) > 0.1f);
        return false;
    }

    private void SetVisible(bool visible)
    {
        foreach (var spriteRenderer in renderers) spriteRenderer.enabled = visible;
    }

    private void OnCollisionEnter2D(Collision2D collision) => TryDealContactDamage(collision.collider);
    private void OnCollisionStay2D(Collision2D collision) => TryDealContactDamage(collision.collider);
    private void OnTriggerStay2D(Collider2D other) => TryDealContactDamage(other);

    private void TryDealContactDamage(Collider2D other)
    {
        if (data == null || !other.CompareTag("Player")) return;

        // Pierwsze trafienie w szarży ma własne obrażenia i nie czeka na przerwę dotyku.
        bool isDashHit = dashLeft > 0f && !dashHit;
        float baseDamage = isDashHit ? data.attack.DashDamage : data.dealsContactDamage ? data.contactDamage : 0f;
        if (baseDamage <= 0f) return;
        if (!isDashHit && Time.time - lastDamageTime < damageCooldown) return;

        if (other.TryGetComponent<Health>(out var playerHealth))
        {
            playerHealth.TakeDamage(baseDamage * (1f + stats.DamagePercent.Value));
            lastDamageTime = Time.time;
            if (isDashHit) dashHit = true;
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
        onEscaped = null;
        SetVisible(true);
        TintTowards(WindupColor, 0f);
        windingUp = false;
        dashLeft = 0f;
        HideTelegraph();
        projectiles = null;
        target = null;
        targetBody = null;
    }
}