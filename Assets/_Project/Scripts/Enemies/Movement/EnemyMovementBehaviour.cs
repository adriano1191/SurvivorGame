using UnityEngine;

// Informacje o konkretnym wrogu przekazywane do zachowań.
public readonly struct EnemyMovementContext
{
    public readonly Collider2D Self;
    public readonly int Layer;
    public readonly Vector2 Position;
    public readonly Vector2 TargetPosition;
    public readonly Vector2 TargetVelocity;
    public readonly float MaxSpeed;
    public readonly float Seed; // 0..1, losowane dla każdego wroga przy pojawieniu się

    public readonly Rect Arena;

    public EnemyMovementContext(Collider2D self, int layer, Vector2 position, Vector2 targetPosition,
                                Vector2 targetVelocity, float maxSpeed, float seed, Rect arena)
    {
        TargetVelocity = targetVelocity;
        MaxSpeed = maxSpeed;
        Seed = seed;
        Self = self;
        Layer = layer;
        Position = position;
        Arena = arena;
        TargetPosition = targetPosition;
    }
}

// Jedno zachowanie odpowiada tylko na pytanie "dokąd chciałbym iść?".
// Asset jest wspólny dla wszystkich wrogów, więc NIE trzymaj w nim stanu konkretnego wroga.
public abstract class EnemyMovementBehaviour : ScriptableObject
{
    // Zwraca kierunek o długości od 0 (obojętne) do 1 (bardzo chcę).
    public abstract Vector2 GetDirection(in EnemyMovementContext context);
}
