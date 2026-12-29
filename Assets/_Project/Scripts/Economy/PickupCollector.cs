using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(StatSheet))]
[RequireComponent(typeof(Wallet))]
public class PickupCollector : MonoBehaviour
{
    [SerializeField] private LayerMask pickupLayer;
    [SerializeField] private float checkInterval = 0.1f;
    [SerializeField] private SoundData pickupSound;

    private StatSheet stats;
    private Wallet wallet;
    private float timer;
    private readonly List<Collider2D> hits = new();
    private ContactFilter2D filter;

    private void Awake()
    {
        stats = GetComponent<StatSheet>();
        wallet = GetComponent<Wallet>();

        filter = new ContactFilter2D();
        filter.SetLayerMask(pickupLayer);
        filter.useTriggers = true; // monety mają collidery typu trigger
    }

    private void Update()
    {
        if (Time.deltaTime <= 0f) return; // gra zamrożona

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = checkInterval;

        int count = Physics2D.OverlapCircle(transform.position, stats.PickupRange.Value, filter, hits);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].TryGetComponent<GoldPickup>(out var coin) && !coin.IsAttracted)
                coin.Attract(transform, HandleArrived);
        }
    }

    private void HandleArrived(GoldPickup coin)
    {
        wallet.Add(coin.Value);
        GameEvents.RaiseGoldCollected(coin.Value);
        if (AudioManager.Instance != null) AudioManager.Instance.Play(pickupSound);
    }
}