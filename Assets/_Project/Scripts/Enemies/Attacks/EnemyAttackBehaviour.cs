using UnityEngine;

// Dane potrzebne w chwili uderzenia.
public readonly struct EnemyAttackContext
{
    public readonly Vector2 Position;
    public readonly Transform Target;
    public readonly Vector2 TargetPosition;
    public readonly float DamageMultiplier; // wzmocnienie z rundy
    public readonly IEnemyProjectileLauncher Projectiles; // null u wroga postawionego ręcznie

    public EnemyAttackContext(Vector2 position, Transform target, float damageMultiplier,
                              IEnemyProjectileLauncher projectiles)
    {
        Position = position;
        Target = target;
        TargetPosition = target.position;
        DamageMultiplier = damageMultiplier;
        Projectiles = projectiles;
    }
}

public interface IEnemyProjectileLauncher
{
    void Launch(EnemyProjectile prefab, Vector2 position, Vector2 direction, float speed, float damage, float lifetime);
}

// Jeden rodzaj ataku. Fazy (odpoczynek → zapowiedź → uderzenie) prowadzi EnemyController,
// a asset mówi tylko, jak długo trwają i co się dzieje przy uderzeniu.
// Asset jest wspólny dla wszystkich wrogów, więc NIE trzymaj w nim stanu konkretnego wroga.
public abstract class EnemyAttackBehaviour : ScriptableObject
{
    [Tooltip("Z jakiej odległości wróg zaczyna atak.")]
    [Min(0f)] public float range = 6f;
    [Tooltip("Przerwa między atakami (sekundy).")]
    [Min(0.1f)] public float cooldown = 2.5f;
    [Tooltip("Zapowiedź: wróg błyska na czerwono, zanim uderzy.")]
    [Min(0f)] public float windup = 0.6f;
    [Tooltip("Prędkość ruchu w czasie zapowiedzi. 0 = staje w miejscu.")]
    [Range(0f, 1f)] public float windupSpeedMultiplier = 0f;

    // Atak, który przejmuje ruch (szarża), nadpisuje te trzy wartości.
    public virtual float DashDuration => 0f;
    public virtual float DashSpeed => 0f;
    public virtual float DashDamage => 0f;

    // Atak z ostrzeżeniem na ziemi (cios obszarowy) nadpisuje te dwie wartości.
    public virtual SpriteRenderer TelegraphPrefab => null;
    public virtual float TelegraphRadius => 0f;

    public abstract void Execute(in EnemyAttackContext context);
}
