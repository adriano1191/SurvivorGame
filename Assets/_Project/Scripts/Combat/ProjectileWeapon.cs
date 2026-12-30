using UnityEngine;

public class ProjectileWeapon : WeaponBehaviour
{
    [SerializeField] private int poolPrewarm = 20;
    [Tooltip("Jak długo po strzale broń celuje we wroga, zanim wróci do pozycji w dłoni.")]
    [SerializeField] private float aimDuration = 0.25f;

    private float aimTimer;

    private ObjectPool<Projectile> pool;
    private Transform poolParent;

    public override void Initialize(WeaponData data, StatSheet stats, Transform owner, LayerMask enemyLayer)
    {
        base.Initialize(data, stats, owner, enemyLayer);

        if (data.projectilePrefab == null)
        {
            Debug.LogWarning($"{data.itemName}: broń dystansowa bez prefabu pocisku.");
            enabled = false;
            return;
        }

        // Kontener w głównej części sceny, nie pod graczem: pociski nie mogą poruszać się razem z nim.
        poolParent = new GameObject($"Pool_{data.itemName}").transform;
        pool = new ObjectPool<Projectile>(data.projectilePrefab, poolPrewarm, poolParent);
    }

    protected override void Attack(Transform target)
    {
        BeginAction();
        aimTimer = aimDuration;

        Vector2 direction = (target.position - transform.position).normalized;
        if (direction == Vector2.zero) return;

        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        transform.localScale = new Vector3(1f, direction.x < 0f ? -1f : 1f, 1f);

        Projectile projectile = pool.Get(transform.position, Quaternion.identity);
        projectile.Launch(direction, Data.projectileSpeed, CalculateDamage(), Data.projectileLifetime, pool.Release);
    }

    protected override void Update()
    {
        base.Update();

        if (aimTimer <= 0f) return;
        aimTimer -= Time.deltaTime;
        if (aimTimer <= 0f) EndAction();
    }

    private void OnDestroy()
    {
        // Broń sprzedana: znika też jej pula pocisków.
        if (poolParent != null) Destroy(poolParent.gameObject);
    }
}