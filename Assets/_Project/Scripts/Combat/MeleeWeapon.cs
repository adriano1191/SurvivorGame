using System.Collections.Generic;
using UnityEngine;

public class MeleeWeapon : WeaponBehaviour
{
    [Tooltip("Sprite pokazywany przez chwilę przy ciosie (tymczasowy efekt zamachu).")]
    [SerializeField] private SpriteRenderer swingVisual;
    [SerializeField] private float swingVisualDuration = 0.12f;

    private readonly List<Collider2D> targets = new();
    private float visualTimer;

    private void Awake()
    {
        if (swingVisual != null) swingVisual.enabled = false;
    }

    protected override void Attack(Transform target)
    {
        Vector2 origin = Owner.position;
        Vector2 aim = ((Vector2)target.position - origin).normalized;
        float halfArc = Data.arcAngle * 0.5f;
        float damage = CalculateDamage();

        int count = FindEnemiesInRange(Data.range, targets);
        for (int i = 0; i < count; i++)
        {
            Collider2D enemy = targets[i];
            if (enemy.transform == Owner) continue;

            // Trafiamy tylko wrogów w kącie ciosu (łuk 360° = wszyscy wokół).
            Vector2 toEnemy = (Vector2)enemy.transform.position - origin;
            if (toEnemy.sqrMagnitude > 0.0001f && Vector2.Angle(aim, toEnemy) > halfArc) continue;

            if (enemy.TryGetComponent<Health>(out var health))
            {
                float applied = health.TakeDamage(damage);
                GameEvents.RaiseDamageDealt(applied);
            }
        }

        ShowSwing();
    }

    protected override void Update()
    {
        base.Update();

        if (visualTimer > 0f)
        {
            visualTimer -= Time.deltaTime;
            if (visualTimer <= 0f && swingVisual != null) swingVisual.enabled = false;
        }
    }

    private void ShowSwing()
    {
        if (swingVisual == null) return;
        swingVisual.enabled = true;
        visualTimer = swingVisualDuration;
    }
}