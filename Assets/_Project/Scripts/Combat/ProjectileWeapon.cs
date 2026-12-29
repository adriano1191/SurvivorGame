using UnityEngine;

public class ProjectileWeapon : WeaponBehaviour
{
    [SerializeField] private int poolPrewarm = 20;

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
        Vector2 direction = (target.position - transform.position).normalized;
        if (direction == Vector2.zero) return;

        Projectile projectile = pool.Get(transform.position, Quaternion.identity);
        projectile.Launch(direction, Data.projectileSpeed, CalculateDamage(), Data.projectileLifetime, pool.Release);
    }

    private void OnDestroy()
    {
        // Broń sprzedana: znika też jej pula pocisków.
        if (poolParent != null) Destroy(poolParent.gameObject);
    }
}