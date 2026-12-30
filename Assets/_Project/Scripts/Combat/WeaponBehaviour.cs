using System.Collections.Generic;
using UnityEngine;

public abstract class WeaponBehaviour : MonoBehaviour
{
    [Tooltip("Kąt broni trzymanej w dłoni (0 = poziomo, 90 = pionowo w górę).")]
    [SerializeField] private float restAngle = 0f;

    protected WeaponData Data { get; private set; }
    protected StatSheet Stats { get; private set; }
    protected Transform Owner { get; private set; }

    public WeaponData WeaponData => Data;

    private float cooldownTimer;
    private ContactFilter2D enemyFilter;
    private readonly List<Collider2D> nearbyBuffer = new();

    private Transform hand;
    private Transform visual;      // odbijany przez CharacterFacing, broń w spoczynku jest jego dzieckiem
    private SpriteRenderer[] renderers;
    private int[] attackOrders;    // kolejność rysowania z prefabu, używana podczas ataku
    private int holdOrder;
    private bool inAction;
    private SpriteRenderer handRenderer; // prawdziwa dłoń przy ciele, ukrywana na czas ataku
    private SpriteRenderer gripHand;     // kopia dłoni lecąca z bronią

    // Obiekt, do którego przyczepiona jest dłoń podczas ataku.
    protected virtual Transform GripAnchor => transform;

    protected float Facing => visual != null && visual.localScale.x < 0f ? -1f : 1f;

    // Rotacja trzymanej broni w świecie: przy zwrocie w lewo jest lustrzana.
    protected Quaternion RestWorldRotation => Quaternion.Euler(0f, 0f, Facing > 0f ? restAngle : 180f - restAngle);

    public virtual void Initialize(WeaponData data, StatSheet stats, Transform owner, LayerMask enemyLayer)
    {
        Data = data;
        Stats = stats;
        Owner = owner;

        enemyFilter = new ContactFilter2D();
        enemyFilter.SetLayerMask(enemyLayer);

        hand = visual = owner;
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        attackOrders = new int[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) attackOrders[i] = renderers[i].sortingOrder;
        if (renderers.Length > 0) holdOrder = attackOrders[0];
    }

    // Wkłada broń do dłoni. sortingOrder liczy się wewnątrz Sorting Group postaci.
    public void AttachTo(Transform handTransform, Transform visualRoot, int sortingOrder)
    {
        ShowGripHand(false); // zmiana dłoni: najpierw oddajemy poprzednią
        hand = handTransform;
        handRenderer = handTransform.GetComponent<SpriteRenderer>();
        visual = visualRoot;
        holdOrder = sortingOrder;
        if (inAction) ShowGripHand(true);
        else Hold();
    }

    // Na czas ataku broń opuszcza dłoń i nie jest odbijana razem z postacią.
    protected void BeginAction()
    {
        inAction = true;
        transform.SetParent(Owner, false);
        transform.position = hand.position;
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;
        for (int i = 0; i < renderers.Length; i++) renderers[i].sortingOrder = attackOrders[i];
        ShowGripHand(true);
    }

    protected void EndAction()
    {
        if (!inAction) return;
        inAction = false;
        ShowGripHand(false);
        Hold();
    }

    // Broń podczas ataku jest rysowana nad całą postacią, więc prawdziwa dłoń zostałaby pod nią.
    // Dlatego chowamy ją i pokazujemy kopię nad uchwytem.
    private void ShowGripHand(bool show)
    {
        if (handRenderer == null) return;

        if (show)
        {
            if (gripHand == null)
            {
                gripHand = new GameObject("GripHand").AddComponent<SpriteRenderer>();
                gripHand.gameObject.layer = gameObject.layer;
                gripHand.transform.SetParent(GripAnchor, false);
            }

            gripHand.sprite = handRenderer.sprite;
            gripHand.sharedMaterial = handRenderer.sharedMaterial;
            gripHand.color = handRenderer.color;
            gripHand.sortingLayerID = handRenderer.sortingLayerID;
            gripHand.sortingOrder = (attackOrders.Length > 0 ? attackOrders[0] : 0) + 1;
        }

        if (gripHand != null) gripHand.enabled = show;
        handRenderer.enabled = !show;
    }

    // Broń sprzedana lub wyłączona w trakcie ataku nie może zostawić postaci bez dłoni.
    protected virtual void OnDisable()
    {
        ShowGripHand(false);
    }

    private void Hold()
    {
        transform.SetParent(visual, false);
        transform.position = hand.position;
        transform.localRotation = Quaternion.Euler(0f, 0f, restAngle);
        transform.localScale = Vector3.one;
        foreach (var sr in renderers) sr.sortingOrder = holdOrder;
    }

    private void LateUpdate()
    {
        if (hand != null) transform.position = hand.position;
    }

    protected virtual void Update()
    {
        if (Data == null || Time.deltaTime <= 0f) return; // brak danych albo gra zamrożona

        cooldownTimer -= Time.deltaTime;

        Transform target = FindNearestEnemy(Data.range);
        if (cooldownTimer > 0f || target == null) return;

        Attack(target);
        cooldownTimer = Data.cooldown / Mathf.Max(0.1f, Stats.AttackSpeed.Value);

        if (AudioManager.Instance != null) AudioManager.Instance.Play(Data.fireSound);
    }

    // Jedyna rzecz, którą każda broń robi po swojemu.
    protected abstract void Attack(Transform target);

    protected float CalculateDamage()
    {
        float attribute = Stats.GetAttribute(Data.scalingAttribute);
        float damage = Data.baseDamage + Data.scalingCoefficient * attribute;
        return damage * (1f + Stats.DamagePercent.Value);
    }

    // Wrogowie w zasięgu liczonym od środka bohatera (nie od dłoni).
    protected int FindEnemiesInRange(float range, List<Collider2D> results)
    {
        return Physics2D.OverlapCircle(Owner.position, range, enemyFilter, results);
    }

    protected Transform FindNearestEnemy(float range)
    {
        int count = FindEnemiesInRange(range, nearbyBuffer);

        Transform nearest = null;
        float nearestSqr = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Transform t = nearbyBuffer[i].transform;
            if (t == Owner) continue;

            float sqr = (t.position - Owner.position).sqrMagnitude;
            if (sqr < nearestSqr)
            {
                nearestSqr = sqr;
                nearest = t;
            }
        }
        return nearest;
    }
}
