using System;
using UnityEngine;

// Pocisk wroga: rani tylko gracza, przez resztę przelatuje.
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyProjectile : MonoBehaviour, IPoolable
{
    private Rigidbody2D rb;
    private float damage;
    private float lifeTimer;
    private Action<EnemyProjectile> onFinished;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Launch(Vector2 direction, float speed, float damage, float lifetime, Action<EnemyProjectile> onFinished)
    {
        this.damage = damage;
        this.lifeTimer = lifetime;
        this.onFinished = onFinished;

        transform.right = direction;
        rb.linearVelocity = direction * speed;
    }

    private void Update()
    {
        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f) Finish();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (onFinished == null || !other.CompareTag("Player")) return;

        if (other.TryGetComponent<Health>(out var health))
        {
            health.TakeDamage(damage);
            Finish();
        }
    }

    private void Finish()
    {
        var callback = onFinished;
        onFinished = null; // jeden pocisk kończy się tylko raz
        callback?.Invoke(this);
    }

    public void OnSpawned() { }

    public void OnDespawned()
    {
        rb.linearVelocity = Vector2.zero;
        onFinished = null;
    }
}
