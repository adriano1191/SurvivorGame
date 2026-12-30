using UnityEngine;

// Wspólny silnik ruchu: łączy kierunki z zachowań i dodaje bezwładność oraz limit skrętu.
public static class EnemyMotor
{
    // Blisko celu wróg skręca sprawniej, żeby nie krążył wokół gracza.
    private const float CloseRange = 1.5f;
    private const float CloseTurnBoost = 3f;

    public static Vector2 NextVelocity(EnemyMovementProfile profile, in EnemyMovementContext context,
                                       Vector2 currentVelocity, float deltaTime)
    {
        Vector2 toTarget = context.TargetPosition - context.Position;
        Vector2 wanted = Vector2.zero;

        if (profile.behaviours.Count == 0)
        {
            wanted = toTarget.normalized;
        }
        else
        {
            foreach (var entry in profile.behaviours)
                if (entry.behaviour != null) wanted += entry.behaviour.GetDirection(context) * entry.weight;
        }

        Vector2 desiredVelocity = Vector2.ClampMagnitude(wanted, 1f) * context.MaxSpeed;

        float turn = profile.turnSpeed;
        if (toTarget.sqrMagnitude < CloseRange * CloseRange) turn *= CloseTurnBoost;

        return Vector3.RotateTowards(currentVelocity, desiredVelocity,
            turn * Mathf.Deg2Rad * deltaTime, profile.acceleration * deltaTime);
    }
}
