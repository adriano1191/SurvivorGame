using System.Collections.Generic;
using UnityEngine;

public class ObjectPool<T> where T : Component
{
    private readonly T prefab;
    private readonly Transform parent;
    private readonly Queue<T> inactive = new();
    private readonly HashSet<T> inactiveSet = new();

    public int TotalCreatedCount { get; private set; }

    public ObjectPool(T prefab, int prewarmCount = 0, Transform parent = null)
    {
        this.prefab = prefab;
        this.parent = parent;

        for (int i = 0; i < prewarmCount; i++)
        {
            T instance = CreateNew();
            instance.gameObject.SetActive(false);
            inactive.Enqueue(instance);
            inactiveSet.Add(instance);
        }
    }

    public T Get(Vector3 position, Quaternion rotation)
    {
        T instance;
        if (inactive.Count > 0)
        {
            instance = inactive.Dequeue();
            inactiveSet.Remove(instance);
        }
        else
        {
            instance = CreateNew();
        }

        instance.transform.SetPositionAndRotation(position, rotation);
        instance.gameObject.SetActive(true);

        if (instance is IPoolable poolable) poolable.OnSpawned();

        return instance;
    }

    public void Release(T instance)
    {
        if (!inactiveSet.Add(instance))
        {
            Debug.LogWarning($"Próba ponownego zwrotu obiektu {instance.name}, który już jest w puli. Zignorowano.");
            return;
        }

        if (instance is IPoolable poolable) poolable.OnDespawned();

        instance.gameObject.SetActive(false);
        inactive.Enqueue(instance);
    }

    private T CreateNew()
    {
        T instance = Object.Instantiate(prefab, parent);
        TotalCreatedCount++;
        return instance;
    }
}