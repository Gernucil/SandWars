/*using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemyCamp : MonoBehaviour
{
    public static EnemyCamp instance;
    [Header("Spawn Point and Spawn Enemys")]
    [SerializeField] private Transform[] _spawnPoint;
    public float _spawnDelay = 1f;
   // public List<EnemyNew> EnemyPrefabs = new();
    public Dictionary<int, PoolObject> EnemyObjectPools = new();
    public SpawnMethod EnemySpawnMethod = SpawnMethod.RoundRobin;
    //////////////////////////////////////////////////
    [Header("Building on the Camp")]
    [SerializeField] private GameObject[] _baseStructure;
    [SerializeField] private int _spawnCount = 10;
    [SerializeField] private int _enemySpawnCount;
    //////////////////////////////////////////////////
    
    private void Awake()
    {
        for (int i = 0; i < EnemyPrefabs.Count; i++)
        {
            EnemyObjectPools.Add(i, PoolObject.CreateInstance(EnemyPrefabs[i], _enemySpawnCount));
        }
    }
    private void Start()
    {
        StartCoroutine(SpawnEnemies());
    }
    private void GetEnemySpawnCount()
    {
        for (int i = 0; i < _baseStructure.Length; i++)
        {
            _enemySpawnCount = _spawnCount;
        }
    }
    private IEnumerator SpawnEnemies()
    {
        WaitForSeconds Wait = new(_spawnDelay);
        GetEnemySpawnCount();
        int SpawnedEnemies = 0;
        while (SpawnedEnemies < _enemySpawnCount) 
        {
            if (EnemySpawnMethod == SpawnMethod.RoundRobin)
            {
                SpawnRoundRobinEnemy(SpawnedEnemies);
            }
            else if (EnemySpawnMethod == SpawnMethod.Random)
            {
                SpawnRandomEnemy();
            }
            SpawnedEnemies++;
            yield return Wait;
        }
    }

    private void SpawnRoundRobinEnemy(int spawnedEnemies)
    {
       // int SpawnIndex = spawnedEnemies % EnemyPrefabs.Count;

        //DoSpawnEnemy(SpawnIndex);
    }
    private void SpawnRandomEnemy() => DoSpawnEnemy(UnityEngine.Random.Range(0, _spawnPoint.Length));
    private void DoSpawnEnemy(int spawnIndex)
    {
        PoolableObject poolableObject = EnemyObjectPools[spawnIndex].GetObject();
        if (poolableObject != null)
        {
            //EnemyNew enemy = poolableObject.GetComponent<EnemyNew>();

            NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();

            int VertexIndex = UnityEngine.Random.Range(0, triangulation.vertices.Length);

            if (NavMesh.SamplePosition(triangulation.vertices[VertexIndex], out NavMeshHit Hit, 2f, 0))
            {
                /*enemy.agent.Warp(Hit.position);
                enemy.agent.enabled = true;
            }
        }
        else
        {
            Debug.LogError($"Unable to fetch enemy of type {spawnIndex} from object pool. Out of objects?");
        }
    }


    public enum SpawnMethod
    {
        RoundRobin,
        Random
    }

    
}*/
