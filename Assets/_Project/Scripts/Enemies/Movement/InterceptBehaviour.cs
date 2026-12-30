using UnityEngine;

// Celuje tam, gdzie cel będzie za chwilę. Używaj zamiast Pościgu.
[CreateAssetMenu(fileName = "Movement_Intercept", menuName = "SurvivorGame/Ruch wroga/Wyprzedzanie")]
public class InterceptBehaviour : EnemyMovementBehaviour
{
    [Tooltip("Najdalej w przyszłość, jaką wróg przewiduje (sekundy).")]
    [SerializeField, Min(0f)] private float maxLeadTime = 0.8f;
    [Tooltip("Bliżej niż tyle idzie już prosto na cel.")]
    [SerializeField, Min(0f)] private float directDistance = 1f;

    public override Vector2 GetDirection(in EnemyMovementContext context)
    {
        float distance = Vector2.Distance(context.Position, context.TargetPosition);
        Vector2 aimPoint = context.TargetPosition;

        if (distance > directDistance)
        {
            float leadTime = Mathf.Min(maxLeadTime, distance / Mathf.Max(0.1f, context.MaxSpeed));
            aimPoint += context.TargetVelocity * leadTime;
        }

        return (aimPoint - context.Position).normalized;
    }
}
