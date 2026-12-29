using System;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class GoldPickup : MonoBehaviour, IPoolable
{
    [Serializable]
    public class ValueTier
    {
        public int minValue = 1;
        public Sprite sprite;
        public float scale = 1f;
    }

    [Tooltip("Wygląd zależny od wartości, od najmniejszej. Np. 1 = moneta, 3+ = kupka monet.")]
    [SerializeField] private ValueTier[] tiers;

    [Header("Przyciąganie")]
    [SerializeField] private float startSpeed = 2f;
    [SerializeField] private float acceleration = 25f;
    [SerializeField] private float collectDistance = 0.2f;

    private SpriteRenderer spriteRenderer;
    private Vector3 baseScale;

    private Transform target;
    private float speed;
    private Action<GoldPickup> onArrived;
    private Action<GoldPickup> release;

    public int Value { get; private set; }
    public bool IsAttracted { get; private set; }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
    }

    public void Setup(int value, Action<GoldPickup> releaseCallback)
    {
        Value = value;
        release = releaseCallback;
        IsAttracted = false;
        target = null;
        onArrived = null;
        ApplyTier();
    }

    public void Attract(Transform newTarget, Action<GoldPickup> onArrivedCallback)
    {
        if (IsAttracted) return;

        IsAttracted = true;
        target = newTarget;
        onArrived = onArrivedCallback;
        speed = startSpeed;
    }

    private void Update()
    {
        if (!IsAttracted || target == null) return;

        speed += acceleration * Time.deltaTime;
        transform.position = Vector3.MoveTowards(transform.position, target.position, speed * Time.deltaTime);

        if ((transform.position - target.position).sqrMagnitude <= collectDistance * collectDistance)
        {
            var arrived = onArrived;
            var releaseToPool = release;
            onArrived = null;

            arrived?.Invoke(this);       // gracz dostaje złoto
            releaseToPool?.Invoke(this); // moneta wraca do puli
        }
    }

    private void ApplyTier()
    {
        if (tiers == null || tiers.Length == 0) return;

        ValueTier chosen = tiers[0];
        foreach (var tier in tiers)
            if (Value >= tier.minValue) chosen = tier;

        if (chosen.sprite != null) spriteRenderer.sprite = chosen.sprite;
        transform.localScale = baseScale * chosen.scale;
    }

    public void OnSpawned() { }

    public void OnDespawned()
    {
        IsAttracted = false;
        target = null;
        onArrived = null;
        release = null;
    }
}