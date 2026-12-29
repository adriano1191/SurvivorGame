using System;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshPro))]
public class DamageNumber : MonoBehaviour, IPoolable
{
    [SerializeField] private float lifetime = 0.6f;
    [SerializeField] private float floatSpeed = 1.5f;

    private TextMeshPro text;
    private Color baseColor;
    private float timer;
    private Action<DamageNumber> onFinished;

    private void Awake()
    {
        text = GetComponent<TextMeshPro>();
        baseColor = text.color;
    }

    public void Show(float amount, Action<DamageNumber> onFinishedCallback)
    {
        onFinished = onFinishedCallback;
        timer = 0f;
        text.text = Mathf.CeilToInt(amount).ToString();
        text.color = baseColor;
    }

    private void Update()
    {
        timer += Time.deltaTime;
        transform.position += Vector3.up * (floatSpeed * Time.deltaTime);

        Color c = baseColor;
        c.a = 1f - Mathf.Clamp01(timer / lifetime);
        text.color = c;

        if (timer >= lifetime) Finish();
    }

    private void Finish()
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