using System;
using UnityEngine;

public class Store : MonoBehaviour
{
    [SerializeField] private int StoredRes;
    public static event Action<int> ResUpdate;

    /// <summary>Хранилище ресурсов текущей сцены. Нужно тем, кто тратит ресурсы (постройка башен).</summary>
    public static Store Instance { get; private set; }

    /// <summary>Сколько ресурсов лежит в хранилище прямо сейчас.</summary>
    public int Resources => StoredRes;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[Store] В сцене несколько хранилищ — используется первое.", this);
            enabled = false;
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        OreStats.OreDestroyed += SetRes;
    }
    private void SetRes(int receviedRes)
    {
        StoredRes += receviedRes;
        ResUpdate?.Invoke(StoredRes);
    }
    private void GetRes(int neededRes) 
    {
        StoredRes -= neededRes;
    }

    /// <summary>
    /// Пытается списать ресурсы. Ничего не списывает, если их не хватает.
    /// </summary>
    /// <param name="amount">Сколько ресурсов нужно. Ноль и отрицательные значения считаются бесплатной покупкой.</param>
    /// <returns><c>true</c>, если ресурсы списаны; <c>false</c>, если их не хватило.</returns>
    public bool TrySpend(int amount)
    {
        if (amount <= 0)
            return true;

        if (StoredRes < amount)
            return false;

        GetRes(amount);
        ResUpdate?.Invoke(StoredRes);
        return true;
    }

    /// <summary>
    /// Возвращает ресурсы в хранилище. Нужен для отката неудачной покупки.
    /// </summary>
    public void Add(int amount)
    {
        if (amount <= 0)
            return;

        SetRes(amount);
    }
}
