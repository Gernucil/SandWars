using System;
using System.Collections.Generic;
using UnityEngine;

public class ComponentManagmentEnemySpawn : MonoBehaviour
{
    public static ComponentManagmentEnemySpawn instance;
    [SerializeField] private  List<GameObject> _globalActiveEnemyList;
    [SerializeField] private int UnitsSpawnCount;
    [SerializeField] private int SpawnDelay;
    [SerializeField] private int _baseTime = 60;
    public static int GlobalUnitsSpawnCount { get; private set; }
    public static int GlobalSpawnDelay { get; private set; }
    public Transform _targetPoint;
    
    private void Awake()
    {
        instance = this;
        GlobalUnitsSpawnCount = UnitsSpawnCount;
        GlobalSpawnDelay = SpawnDelay;        
    }
    private void OnEnable()
    {
        Camp_EnemySpawn.EnemyObject += AddList;
    }
    public void AddList(GameObject Enemy)
    {
        _globalActiveEnemyList.Add(Enemy);
    }
    public int SetTime()
    {
        int time = (_globalActiveEnemyList.Count / SpawnDelay) + _baseTime;
        return time;
    }
}
