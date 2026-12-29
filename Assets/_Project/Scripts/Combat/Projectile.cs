using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour, IPoolable
{
    private Rigidbody2D rb;
    private float damage;
    private float lifeTimer;
    private bool finished;
    private Action<Projectile> onFinished;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Launch(Vector2 direction, float speed, float damage, float lifetime, Action<Projectile> onFinished)
    {
        this.damage = damage;
        this.lifeTimer = lifetime;
        this.onFinished = onFinished;
        finished = false;

        transform.right = direction; // obraca pocisk w stronę lotu
        rb.linearVelocity = direction * speed;
    }

    private void Update()
    {
        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f) Finish();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (finished) return;

        if (other.TryGetComponent<Health>(out var targetHealth))
        {
            float applied = targetHealth.TakeDamage(damage);
            GameEvents.RaiseDamageDealt(applied);
            Finish();
        }
    }

    private void Finish()
    {
        if (finished) return;
        finished = true;

        if (onFinished != null) onFinished(this);
        else gameObject.SetActive(false);
    }

    public void OnSpawned()
    {
        finished = false;
    }

    public void OnDespawned()
    {
        rb.linearVelocity = Vector2.zero;
        onFinished = null;
    }
}