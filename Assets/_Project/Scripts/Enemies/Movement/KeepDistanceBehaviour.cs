using UnityEngine;

// Podchodzi na wybraną odległość, cofa się, gdy cel jest bliżej, a w zasięgu krąży bokiem.
[CreateAssetMenu(fileName = "Movement_KeepDistance", menuName = "SurvivorGame/Ruch wroga/Trzymanie dystansu")]
public class KeepDistanceBehaviour : EnemyMovementBehaviour
{
    [SerializeField, Min(0.5f)] private float preferredDistance = 4f;
    [Tooltip("Margines wokół dystansu, w którym wróg tylko krąży.")]
    [SerializeField, Min(0f)] private float tolerance = 0.75f;
    [SerializeField, Range(0f, 1f)] private float strafeStrength = 0.4f;

    public override Vector2 GetDirection(in EnemyMovementContext context)
    {
        Vector2 toTarget = context.TargetPosition - context.Position;
        float distance = toTarget.magnitude;

        if (distance > preferredDistance + tolerance) return toTarget.normalized;
        if (distance < preferredDistance - tolerance) return Steering.Escape(context);

        float side = context.Seed < 0.5f ? -1f : 1f;
        return Vector2.Perpendicular(toTarget.normalized) * (side * strafeStrength);
    }
}
