using UnityEngine;

// Ucieka, gdy cel jest blisko. Gdy jest daleko, leniwie się kręci. Używaj zamiast Pościgu.
[CreateAssetMenu(fileName = "Movement_Flee", menuName = "SurvivorGame/Ruch wroga/Ucieczka")]
public class FleeBehaviour : EnemyMovementBehaviour
{
    [Tooltip("Bliżej niż tyle wróg ucieka.")]
    [SerializeField, Min(0f)] private float panicDistance = 5f;
    [Tooltip("Siła kręcenia się, gdy cel jest daleko (0 = stoi).")]
    [SerializeField, Range(0f, 1f)] private float wanderStrength = 0.35f;

    public override Vector2 GetDirection(in EnemyMovementContext context)
    {
        if (Vector2.Distance(context.Position, context.TargetPosition) < panicDistance)
            return Steering.Escape(context);

        // Przy ścianie wraca do środka, dalej od niej błądzi.
        Vector2 inside = Steering.ClampInside(context.Position, context.Arena);
        if (inside != context.Position) return (context.Arena.center - context.Position).normalized * wanderStrength;

        float angle = context.Seed * Mathf.PI * 2f + Time.time * 0.6f;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * wanderStrength;
    }
}
