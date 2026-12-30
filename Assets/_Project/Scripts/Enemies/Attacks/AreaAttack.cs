using UnityEngine;

// Uderzenie w ziemię wokół wroga. W czasie zapowiedzi widać okrąg, z którego trzeba wyjść.
[CreateAssetMenu(fileName = "Attack_Area", menuName = "SurvivorGame/Atak wroga/Cios obszarowy")]
public class AreaAttack : EnemyAttackBehaviour
{
    [Tooltip("Sprite koła o promieniu 1 jednostki. Skaluje się do promienia ataku.")]
    [SerializeField] private SpriteRenderer telegraphPrefab;
    [SerializeField, Min(0.1f)] private float radius = 2.2f;
    [SerializeField, Min(0f)] private float damage = 18f;
    [SerializeField, Min(0f)] private float shakeStrength = 0.15f;

    public override SpriteRenderer TelegraphPrefab => telegraphPrefab;
    public override float TelegraphRadius => radius;

    public override void Execute(in EnemyAttackContext context)
    {
        if (CameraShake.Instance != null) CameraShake.Instance.Shake(shakeStrength, 0.15f);

        if (Vector2.Distance(context.Position, context.TargetPosition) <= radius
            && context.Target.TryGetComponent<Health>(out var health))
            health.TakeDamage(damage * context.DamageMultiplier);
    }
}
