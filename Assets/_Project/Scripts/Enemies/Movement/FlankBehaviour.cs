using UnityEngine;

// Spycha w bok od linii do celu. Razem z Pościgiem daje podejście łukiem z boku.
// Każdy wróg ma swoją stronę, więc grupa rozchodzi się w obie.
[CreateAssetMenu(fileName = "Movement_Flank", menuName = "SurvivorGame/Ruch wroga/Oskrzydlanie")]
public class FlankBehaviour : EnemyMovementBehaviour
{
    [Tooltip("Bliżej niż tyle wróg przestaje oskrzydlać i idzie prosto na cel.")]
    [SerializeField, Min(0f)] private float closeDistance = 1f;
    [Tooltip("Od tej odległości oskrzydlanie działa z pełną siłą.")]
    [SerializeField, Min(0f)] private float fullDistance = 3f;

    public override Vector2 GetDirection(in EnemyMovementContext context)
    {
        Vector2 toTarget = context.TargetPosition - context.Position;
        float strength = Mathf.InverseLerp(closeDistance, fullDistance, toTarget.magnitude);
        float side = context.Seed < 0.5f ? -1f : 1f;

        return Vector2.Perpendicular(toTarget.normalized) * (side * strength);
    }
}
