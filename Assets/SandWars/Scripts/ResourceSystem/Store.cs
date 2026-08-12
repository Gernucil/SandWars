using System;
using UnityEngine;

public class Store : MonoBehaviour
{
    [SerializeField] private int StoredRes;
    public static event Action<int> ResUpdate;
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
}
