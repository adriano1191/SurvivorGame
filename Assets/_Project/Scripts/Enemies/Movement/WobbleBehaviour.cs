using UnityEngine;

// Wężykowanie. Każdy wróg ma inną fazę, więc nie kołyszą się równo.
[CreateAssetMenu(fileName = "Movement_Wobble", menuName = "SurvivorGame/Ruch wroga/Wężykowanie")]
public class WobbleBehaviour : EnemyMovementBehaviour
{
    [Tooltip("Pełne wahnięcia na sekundę.")]
    [SerializeField, Min(0f)] private float frequency = 1.2f;
    [Tooltip("Bliżej niż tyle wężykowanie słabnie, żeby wróg trafiał w cel.")]
    [SerializeField, Min(0.1f)] private float fadeDistance = 1.5f;

    public override Vector2 GetDirection(in EnemyMovementContext context)
    {
        Vector2 toTarget = context.TargetPosition - context.Position;
        float strength = Mathf.Clamp01(toTarget.magnitude / fadeDistance);
        float wave = Mathf.Sin((Time.time * frequency + context.Seed) * 2f * Mathf.PI);

        return Vector2.Perpendicular(toTarget.normalized) * (wave * strength);
    }
}
