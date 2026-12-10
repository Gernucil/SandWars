using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Глобальные настройки спавна врагов: сколько юнитов даёт одно здание,
/// задержка между появлением и общий список созданных юнитов.
/// <para>
/// Класс оставлен под старым именем, потому что лежит на объекте в сцене
/// и переименование сломало бы ссылку без ручной правки в редакторе.
/// </para>
/// </summary>
public class ComponentManagmentEnemySpawn : MonoBehaviour
{
    public static ComponentManagmentEnemySpawn instance;

    [SerializeField] private List<GameObject> _globalActiveEnemyList;
    [SerializeField] private int UnitsSpawnCount;
    [SerializeField] private float SpawnDelay;

    [Tooltip("Базовая длительность волны в секундах")]
    [SerializeField] private int _baseTime = 60;

    /// <summary>Сколько юнитов спавнит одно здание лагеря.</summary>
    public static int GlobalUnitsSpawnCount { get; private set; }

    /// <summary>Задержка между появлением юнитов, секунд.</summary>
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

    /// <summary>Запоминает созданного юнита — по их количеству считается длина волны.</summary>
    public void AddList(GameObject enemy)
    {
        if (enemy != null)
            _globalActiveEnemyList.Add(enemy);
    }

    /// <summary>Длительность волны: по секунде на каждого юнита плюс база.</summary>
    public float SetTime()
    {
        if (SpawnDelay <= 0)
            SpawnDelay = 0.1f;

        float time = (_globalActiveEnemyList.Count * SpawnDelay) + _baseTime;
        return Mathf.Max(1f, time);
    }
}
