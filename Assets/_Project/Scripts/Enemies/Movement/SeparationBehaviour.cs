using System.Collections.Generic;
using UnityEngine;

// Odpychanie od sąsiadów, żeby tłum się rozlewał zamiast iść jeden za drugim.
[CreateAssetMenu(fileName = "Movement_Separation", menuName = "SurvivorGame/Ruch wroga/Separacja")]
public class SeparationBehaviour : EnemyMovementBehaviour
{
    [Tooltip("Z jakiej odległości sąsiad zaczyna przeszkadzać (jednostki świata).")]
    [SerializeField, Min(0.1f)] private float radius = 0.8f;

    private static readonly List<Collider2D> neighbours = new();

    public override Vector2 GetDirection(in EnemyMovementContext context)
    {
        var filter = new ContactFilter2D();
        filter.SetLayerMask(1 << context.Layer); // tylko inni wrogowie

        int count = Physics2D.OverlapCircle(context.Position, radius, filter, neighbours);
        Vector2 push = Vector2.zero;

        for (int i = 0; i < count; i++)
        {
            Collider2D other = neighbours[i];
            if (other == context.Self) continue;

            Vector2 away = context.Position - (Vector2)other.transform.position;
            float distance = away.magnitude;
            if (distance < 0.001f) away = Random.insideUnitCircle; // stoją dokładnie w tym samym miejscu

            // Im bliżej, tym mocniej.
            push += away.normalized * Mathf.Clamp01(1f - distance / radius);
        }

        return Vector2.ClampMagnitude(push, 1f);
    }
}
