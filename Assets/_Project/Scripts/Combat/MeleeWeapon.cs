using System.Collections.Generic;
using UnityEngine;

public enum MeleeStyle
{
    Sweep,  // zamaszysty cios po łuku (arcAngle z WeaponData)
    Thrust  // pchnięcie w linii prostej
}

public class MeleeWeapon : WeaponBehaviour
{
    // Część ruchu w zamachu: dojście na początek łuku, sam cios, powrót.
    private const float SweepStart = 0.25f;
    private const float SweepEnd = 0.75f;

    [SerializeField] private MeleeStyle style = MeleeStyle.Sweep;
    [Tooltip("Obiekt z grafiką, który rusza się podczas ataku. Pivot = uchwyt broni.")]
    [SerializeField] private Transform pivot;
    [Tooltip("Czas całego ataku w sekundach (skracany, gdy broń atakuje szybciej).")]
    [SerializeField] private float attackDuration = 0.25f;
    [Tooltip("Odległość od uchwytu do czubka broni (lokalnie).")]
    [SerializeField] private float tipLength = 0.7f;
    [Tooltip("Szerokość trafienia pchnięcia (w jednostkach świata).")]
    [SerializeField] private float thrustWidth = 0.4f;

    public MeleeStyle Style => style;

    private readonly List<Collider2D> targets = new();
    private readonly HashSet<Collider2D> alreadyHit = new();

    private bool attacking;
    private float elapsed;
    private float duration;
    private float damage;
    private Vector2 aim;
    private float side = 1f; // -1 przy ataku w lewo: odbicie, żeby ostrze było po właściwej stronie

    protected override void Attack(Transform target)
    {
        aim = ((Vector2)(target.position - Owner.position)).normalized;
        if (aim == Vector2.zero) aim = Vector2.right;

        side = aim.x < 0f ? -1f : 1f;
        damage = CalculateDamage();

        float cooldown = Data.cooldown / Mathf.Max(0.1f, Stats.AttackSpeed.Value);
        duration = Mathf.Max(0.05f, Mathf.Min(attackDuration, cooldown * 0.9f));
        elapsed = 0f;
        attacking = true;
        alreadyHit.Clear();
        BeginAction();
    }

    protected override void Update()
    {
        base.Update();
        if (pivot == null || !attacking || Time.deltaTime <= 0f) return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        if (style == MeleeStyle.Sweep) AnimateSweep(t);
        else AnimateThrust(t);

        if (t >= 1f)
        {
            ResetPivot();
            EndAction();
        }
    }

    private void AnimateSweep(float t)
    {
        float halfArc = Data.arcAngle * 0.5f;
        float swing = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SweepStart, SweepEnd, t));
        float angle = Mathf.Lerp(halfArc, -halfArc, swing); // liczony względem celu
        Vector2 direction = Quaternion.Euler(0f, 0f, angle * side) * aim;

        Vector3 onArc = Owner.position + (Vector3)(direction * GripDistance());

        // 0 = broń w dłoni, 1 = broń na łuku
        float blend = t < SweepStart ? t / SweepStart
                    : t > SweepEnd ? (1f - t) / (1f - SweepEnd)
                    : 1f;
        Pose(onArc, direction, blend);

        if (t >= SweepStart) HitSweep(halfArc, angle);
    }

    private void AnimateThrust(float t)
    {
        float extend = Mathf.Sin(t * Mathf.PI); // tam i z powrotem
        Pose(Owner.position + (Vector3)(aim * GripDistance()), aim, extend);

        // Rani tylko w drodze do przodu (i w punkcie maksymalnego wysunięcia).
        if (elapsed - Time.deltaTime < duration * 0.5f)
            HitThrust(t >= 0.5f ? Data.range : Data.range * extend);
    }

    private float TipWorldLength() => tipLength * transform.lossyScale.x;

    // Jak daleko od bohatera musi być uchwyt, żeby czubek sięgał na pełny zasięg.
    private float GripDistance() => Mathf.Max(0f, Data.range - TipWorldLength());

    private void Pose(Vector3 attackPosition, Vector2 direction, float blend)
    {
        SetFlip(blend > 0.5f ? side : Facing);
        pivot.position = Vector3.Lerp(transform.position, attackPosition, blend);
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        pivot.rotation = Quaternion.Slerp(RestWorldRotation, Quaternion.Euler(0f, 0f, angle), blend);
    }

    private void HitSweep(float halfArc, float currentAngle)
    {
        int count = FindEnemiesInRange(Data.range, targets);
        for (int i = 0; i < count; i++)
        {
            Collider2D enemy = targets[i];
            Vector2 toEnemy = enemy.bounds.center - Owner.position;
            float distance = toEnemy.magnitude;

            if (distance > 0.0001f)
            {
                float enemyAngle = Vector2.SignedAngle(aim, toEnemy) * side;
                float margin = Mathf.Atan2(HalfWidthAcross(enemy, toEnemy / distance), distance) * Mathf.Rad2Deg;
                // Trafiamy to, przez co ostrze już przeszło.
                if (enemyAngle > halfArc + margin || enemyAngle < currentAngle - margin) continue;
            }

            Hit(enemy);
        }
    }

    private void HitThrust(float reach)
    {
        int count = FindEnemiesInRange(Data.range, targets);
        for (int i = 0; i < count; i++)
        {
            Collider2D enemy = targets[i];
            Vector2 toEnemy = enemy.bounds.center - Owner.position;
            float radius = HalfWidthAcross(enemy, aim);

            float along = Mathf.Clamp(Vector2.Dot(toEnemy, aim), 0f, reach);
            float limit = thrustWidth * 0.5f + radius;
            if ((toEnemy - aim * along).sqrMagnitude > limit * limit) continue;

            Hit(enemy);
        }
    }

    // Połowa szerokości wroga widziana w poprzek danego kierunku.
    // Kapsuła jest wyższa niż szersza, więc cios z boku i z góry "widzi" inny rozmiar.
    private static float HalfWidthAcross(Collider2D enemy, Vector2 direction)
    {
        Vector2 extents = enemy.bounds.extents;
        return Mathf.Abs(direction.y) * extents.x + Mathf.Abs(direction.x) * extents.y;
    }

    private void Hit(Collider2D enemy)
    {
        if (enemy.transform == Owner || !alreadyHit.Add(enemy)) return;

        if (enemy.TryGetComponent<Health>(out var health))
        {
            float applied = health.TakeDamage(damage);
            GameEvents.RaiseDamageDealt(applied);
        }
    }

    private void SetFlip(float sign)
    {
        pivot.localScale = new Vector3(1f, sign, 1f);
    }

    private void ResetPivot()
    {
        attacking = false;
        if (pivot == null) return;
        pivot.localPosition = Vector3.zero;
        pivot.localRotation = Quaternion.identity;
        pivot.localScale = Vector3.one;
    }

    // Dłoń leci razem z grafiką, czyli z pivotem.
    protected override Transform GripAnchor => pivot != null ? pivot : transform;

    protected override void OnDisable()
    {
        ResetPivot();
        base.OnDisable();
    }
}
