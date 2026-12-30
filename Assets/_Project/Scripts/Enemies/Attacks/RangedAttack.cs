using UnityEngine;

// Strzela w miejsce, w którym cel jest w chwili strzału.
[CreateAssetMenu(fileName = "Attack_Ranged", menuName = "SurvivorGame/Atak wroga/Pocisk")]
public class RangedAttack : EnemyAttackBehaviour
{
    [SerializeField] private EnemyProjectile projectilePrefab;
    [SerializeField, Min(0f)] private float damage = 6f;
    [SerializeField, Min(0.1f)] private float projectileSpeed = 5f;
    [SerializeField, Min(0.1f)] private float projectileLifetime = 3f;

    public override void Execute(in EnemyAttackContext context)
    {
        if (context.Projectiles == null || projectilePrefab == null) return;

        Vector2 direction = (context.TargetPosition - context.Position).normalized;
        context.Projectiles.Launch(projectilePrefab, context.Position, direction, projectileSpeed,
                                   damage * context.DamageMultiplier, projectileLifetime);
    }
}
