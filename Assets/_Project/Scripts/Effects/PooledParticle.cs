using System;
using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class PooledParticle : MonoBehaviour, IPoolable
{
    private ParticleSystem ps;
    private Action<PooledParticle> onFinished;

    private void Awake()
    {
        ps = GetComponent<ParticleSystem>();
        var main = ps.main;
        main.stopAction = ParticleSystemStopAction.Callback;
    }

    public void Play(Color color, Action<PooledParticle> onFinishedCallback)
    {
        onFinished = onFinishedCallback;
        var main = ps.main;
        main.startColor = color;
        ps.Clear();
        ps.Play();
    }

    // Unity wywołuje tę metodę sama, gdy system cząsteczek skończy działać.
    private void OnParticleSystemStopped()
    {
        var callback = onFinished;
        onFinished = null;

        if (callback != null) callback(this);
        else gameObject.SetActive(false);
    }

    public void OnSpawned() { }

    public void OnDespawned()
    {
        onFinished = null;
    }
}