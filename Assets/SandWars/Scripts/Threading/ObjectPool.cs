using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Может принимать как один Transform, так и List<Transform> для случайного спавна на разных точках
/// </summary>
/// <typeparam name="T"></typeparam>
public class ObjectPool<T> where T : MonoBehaviour
{
    private readonly T prefab;
    private readonly Transform parent;
    private readonly Queue<T> pool = new();

    public ObjectPool(T prefab, Transform parent, int initialSize)
    {
        if (initialSize < 0) throw new ArgumentOutOfRangeException(nameof(initialSize), $"Initial size must be non-negative, got {initialSize}");

        this.prefab = prefab ?? throw new ArgumentNullException(nameof(prefab), $"префаб пустой дура");
        this.parent = parent != null ? parent : throw new ArgumentNullException(nameof(parent), $"родителя нет дура");

        for (int i = 0; i < initialSize; i++)
        {
            CreateObject();
        }
    }

    private T CreateObject()
    {
        var instance = UnityEngine.Object.Instantiate(prefab, parent);
        instance.gameObject.SetActive(false);
        pool.Enqueue(instance);
        return instance;
    }

    public T Get()
    {
        if (pool.Count == 0)
        {
            CreateObject();
        }
        var instance = pool.Dequeue();
        instance.gameObject.SetActive(true);
        return instance;
    }

    public void Return(T instance)
    {
        if (instance == null) throw new ArgumentNullException(nameof(instance));
        
        instance.gameObject.SetActive(false);
        pool.Enqueue(instance);
        
    }
}


