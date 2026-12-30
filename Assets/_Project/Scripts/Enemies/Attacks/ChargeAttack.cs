using UnityEngine;

// Po zapowiedzi pędzi po prostej w miejsce, gdzie cel był w chwili startu. Ruch prowadzi EnemyController.
[CreateAssetMenu(fileName = "Attack_Charge", menuName = "SurvivorGame/Atak wroga/Szarża")]
public class ChargeAttack : EnemyAttackBehaviour
{
    [SerializeField, Min(0.1f)] private float dashSpeed = 9f;
    [SerializeField, Min(0.05f)] private float dashDuration = 0.45f;
    [Tooltip("Obrażenia za trafienie w szarży (zastępują obrażenia od dotyku).")]
    [SerializeField, Min(0f)] private float damage = 12f;

    public override float DashDuration => dashDuration;
    public override float DashSpeed => dashSpeed;
    public override float DashDamage => damage;

    public override void Execute(in EnemyAttackContext context) { }
}
