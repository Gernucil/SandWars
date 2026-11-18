using Mono.Cecil;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class Camp_EnemySpawn : MonoBehaviour
{
    //////////////////////////////////////////////////
    [Header("Units prefab")]
    [SerializeField] private GameObject _prefab;
    //////////////////////////////////////////////////
    [Header("Units spawnpoint")]
    [SerializeField] private Transform[] _spawnPoint;
    //////////////////////////////////////////////////
    [Header("Units dead and alive list")]
    [SerializeField] private List<GameObject> _enemy;
    [SerializeField] private List<GameObject> _enemyDead;
    //////////////////////////////////////////////////
    [Header("Builds")]
    [SerializeField] private List<GameObject> _buildCount;
    //////////////////////////////////////////////////
    [Header("Camp spawn stats")]
    [SerializeField] private int _spawnCount;
    [SerializeField] private int _enemySpawnCount;
    [SerializeField] private int _activeUnits;
    //////////////////////////////////////////////////    
    [Header("Needed components from scene")]
    [SerializeField] private CalculateUnitCost _unitCalculate;
    //////////////////////////////////////////////////
    private WaitForSeconds wait;
    private bool _isAttackTime;

    public static event Action<int> UnitsCount;
    public static event Action<GameObject> EnemyObject;

    private void Awake()
    {
        _spawnCount = ComponentManagmentEnemySpawn.GlobalUnitsSpawnCount;
        _prefab = Resources.Load<GameObject>("Prefabs/Tyler");
        wait = new(ComponentManagmentEnemySpawn.GlobalSpawnDelay);
    }
    private void OnEnable()
    {
        
        Subscribe();
        SpawnEnemy(); // юнитов нужно спавнить при появлении лагеря, чтобы дальше их обрабатывать
        StartCoroutine(GetEnemyActive());
    }
    private void SpawnEnemy() // в список засовываем врагов, которых будем обрабатывать
    {
        GetEnemyCount();
        UnitsCount?.Invoke(_enemySpawnCount);
        for (int i = 0; i < _enemySpawnCount; i++)
        {
            _enemy.Add(CreateEnemy());
            EnemyObject?.Invoke(_enemy[i]);
        }
    }
    private void GetEnemyCount() //считаем количество врагов в зависимости от зданий в лагере
    {
        for (int i = 0; i < _buildCount.Count; i++)
        {
            _enemySpawnCount += _spawnCount;
        }
        
    }
    private GameObject CreateEnemy() //создаёт врага на одной из _spawnPoint и возвращает его в список со всеми позициями
    {
        var point = _spawnPoint[Random.Range(0, _spawnPoint.Length)];
        var enemy = Instantiate(_prefab, point);
        enemy.transform.localScale = new Vector3(Random.Range(0.3f, 0.6f), Random.Range(0.3f, 0.7f), Random.Range(0.3f, 0.6f));
        enemy.GetComponent<Enemy_Stats>().Links(_unitCalculate);
        enemy.SetActive(false);
        enemy.transform.position = point.transform.position;
        return enemy;
    }
    private IEnumerator GetEnemyActive() //активируем юнитов на сцене if (_isAttackTime == false)
    {
        if (_isAttackTime == false)
        {
            for (int i = 0; i < _enemy.Count; i++)
            {
                _enemy[i].SetActive(true);
                yield return wait;
            }
        }
    }
    private void GetAttackTime(bool Attack) { _isAttackTime = Attack; }
    private void CallMethods()
    {
        UpdateGameObjectsList();
        StartCoroutine(GetEnemyActive());
    }
    private void UpdateGameObjectsList()
    {
        _enemyDead.Clear();
        _enemy.AddRange(_enemyDead);
    }
    private void OnDisable()
    {
        StopAllCoroutines();
        Unsubscribe();
    }
    private void OnDestroy()
    {
        StopAllCoroutines();
        Unsubscribe();
    }
    private void Subscribe()
    {
        UI_SkeletonTimer.UpdateWavesCount += CallMethods;
        UI_SkeletonTimer.IsAttackTime += GetAttackTime;
    }
    private void Unsubscribe()
    {
        UI_SkeletonTimer.UpdateWavesCount -= CallMethods;
        UI_SkeletonTimer.IsAttackTime -= GetAttackTime;
    }
}


