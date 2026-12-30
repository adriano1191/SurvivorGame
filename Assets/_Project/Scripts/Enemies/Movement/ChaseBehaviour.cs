using UnityEngine;

[CreateAssetMenu(fileName = "Movement_Chase", menuName = "SurvivorGame/Ruch wroga/Pościg")]
public class ChaseBehaviour : EnemyMovementBehaviour
{
    public override Vector2 GetDirection(in EnemyMovementContext context)
    {
        return (context.TargetPosition - context.Position).normalized;
    }
}
