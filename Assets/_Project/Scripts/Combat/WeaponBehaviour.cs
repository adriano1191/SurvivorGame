using System.Collections.Generic;
using UnityEngine;

public abstract class WeaponBehaviour : MonoBehaviour
{
    protected WeaponData Data { get; private set; }
    protected StatSheet Stats { get; private set; }
    protected Transform Owner { get; private set; }

    public WeaponData WeaponData => Data;

    private float cooldownTimer;
    private ContactFilter2D enemyFilter;
    private readonly List<Collider2D> nearbyBuffer = new();

    public virtual void Initialize(WeaponData data, StatSheet stats, Transform owner, LayerMask enemyLayer)
    {
        Data = data;
        Stats = stats;
        Owner = owner;

        enemyFilter = new ContactFilter2D();
        enemyFilter.SetLayerMask(enemyLayer);
    }

    protected virtual void Update()
    {
        if (Data == null || Time.deltaTime <= 0f) return; // brak danych albo gra zamrożona

        cooldownTimer -= Time.deltaTime;

        Transform target = FindNearestEnemy(Data.range);
        if (target != null) AimAt(target.position);

        if (cooldownTimer > 0f || target == null) return;

        Attack(target);
        cooldownTimer = Data.cooldown / Mathf.Max(0.1f, Stats.AttackSpeed.Value);

        if (AudioManager.Instance != null) AudioManager.Instance.Play(Data.fireSound);
    }

    // Jedyna rzecz, którą każda broń robi po swojemu.
    protected abstract void Attack(Transform target);

    protected float CalculateDamage()
    {
        float attribute = Stats.GetAttribute(Data.scalingAttribute);
        float damage = Data.baseDamage + Data.scalingCoefficient * attribute;
        return damage * (1f + Stats.DamagePercent.Value);
    }

    // Wrogowie w zasięgu liczonym od środka bohatera (nie od dłoni).
    protected int FindEnemiesInRange(float range, List<Collider2D> results)
    {
        return Physics2D.OverlapCircle(Owner.position, range, enemyFilter, results);
    }

    protected Transform FindNearestEnemy(float range)
    {
        int count = FindEnemiesInRange(range, nearbyBuffer);

        Transform nearest = null;
        float nearestSqr = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Transform t = nearbyBuffer[i].transform;
            if (t == Owner) continue;

            float sqr = (t.position - Owner.position).sqrMagnitude;
            if (sqr < nearestSqr)
            {
                nearestSqr = sqr;
                nearest = t;
            }
        }
        return nearest;
    }

    private void AimAt(Vector3 point)
    {
        Vector2 direction = point - transform.position;
        if (direction.sqrMagnitude > 0.0001f) transform.right = direction;
    }
}