using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Глобальные настройки спавна врагов. Имя класса старое — не переименовываем,
/// чтобы не сломать ссылку в сцене.
/// </summary>
public class ComponentManagmentEnemySpawn : MonoBehaviour
{
    public static ComponentManagmentEnemySpawn instance;

    [SerializeField] private List<GameObject> _globalActiveEnemyList;
    [SerializeField] private int UnitsSpawnCount;
    [SerializeField] private float SpawnDelay;

    [Tooltip("Базовая длительность волны в секундах")]
    [SerializeField] private int _baseTime = 60;

    /// <summary>Сколько юнитов спавнит одно здание.</summary>
    public static int GlobalUnitsSpawnCount { get; private set; }

    /// <summary>Задержка между появлением юнитов, в секундах.</summary>
    public static float GlobalSpawnDelay { get; private set; }

    public Transform _targetPoint;

    private void Awake()
    {
        instance = this;
        GlobalUnitsSpawnCount = UnitsSpawnCount;
        GlobalSpawnDelay = SpawnDelay;
    }

    private void OnEnable() => Camp_EnemySpawn.EnemyObject += AddList;

    private void OnDisable() => Camp_EnemySpawn.EnemyObject -= AddList;

    /// <summary>Запоминает созданного юнита — по их числу считается длина волны.</summary>
    public void AddList(GameObject enemy)
    {
        if (enemy != null)
            _globalActiveEnemyList.Add(enemy);
    }

    /// <summary>Длительность волны: база плюс задержка на каждого юнита.</summary>
    public float SetTime()
    {
        if (SpawnDelay <= 0)
            SpawnDelay = 0.1f;

        float time = (_globalActiveEnemyList.Count * SpawnDelay) + _baseTime;
        return Mathf.Max(1f, time);
    }
}
