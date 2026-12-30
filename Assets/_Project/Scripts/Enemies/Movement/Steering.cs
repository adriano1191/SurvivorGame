using UnityEngine;

// Pomocnicze wyliczenia wspólne dla zachowań.
public static class Steering
{
    private const int Directions = 16;
    private const float LookAhead = 2f;
    private const float WallMargin = 0.6f;

    // Kierunek ucieczki od celu, który nie kończy się w ścianie ani w rogu.
    // Sprawdza kilkanaście kierunków i wybiera ten, po którym wróg będzie najdalej od celu.
    public static Vector2 Escape(in EnemyMovementContext context)
    {
        Vector2 away = (context.Position - context.TargetPosition).normalized;
        float side = context.Seed < 0.5f ? -1f : 1f;
        Vector2 sideways = Vector2.Perpendicular(away) * side;

        Vector2 best = away;
        float bestScore = float.MinValue;

        for (int i = 0; i < Directions; i++)
        {
            float angle = i * Mathf.PI * 2f / Directions;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 point = ClampInside(context.Position + direction * LookAhead, context.Arena);

            float score = Vector2.Distance(point, context.TargetPosition)
                        + 0.5f * Vector2.Distance(point, context.Position) // ściana skraca drogę, więc traci
                        + 0.5f * Vector2.Dot(direction, away)
                        + 0.1f * Vector2.Dot(direction, sideways);          // każdy woli swoją stronę, bez drgania

            if (score > bestScore)
            {
                bestScore = score;
                best = direction;
            }
        }

        return best;
    }

    public static Vector2 ClampInside(Vector2 point, Rect arena)
    {
        return new Vector2(
            Mathf.Clamp(point.x, arena.xMin + WallMargin, arena.xMax - WallMargin),
            Mathf.Clamp(point.y, arena.yMin + WallMargin, arena.yMax - WallMargin));
    }
}
