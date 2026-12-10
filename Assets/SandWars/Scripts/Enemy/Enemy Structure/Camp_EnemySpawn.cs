using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Random = UnityEngine.Random;

/// <summary>
/// Спавн и переиспользование юнитов одного лагеря.
/// <para>
/// Вместо <c>Instantiate</c> на каждую волну используется
/// <see cref="ObjectPool{T}"/> из <c>UnityEngine.Pool</c>: мёртвые юниты
/// не уничтожаются, а прячутся и выдаются снова.
/// </para>
/// </summary>
public class Camp_EnemySpawn : MonoBehaviour
{
    [Header("Units prefab")]
    [Tooltip("Если пусто — берём Resources/Prefabs/Tyler")]
    [SerializeField] private GameObject _prefab;

    [Header("Units spawnpoint")]
    [SerializeField] private Transform[] _spawnPoint;

    [Header("Builds")]
    [Tooltip("Сколько юнитов даёт одно здание лагеря")]
    [SerializeField] private List<GameObject> _buildCount;

    [Header("Needed components from scene")]
    [SerializeField] private CalculateUnitCost _unitCalculate;
    [SerializeField] private Camp_PathProvider _pathProvider;

    /// <summary>Сколько всего юнитов в лагере (для подсчёта цены убийства).</summary>
    public static event Action<int> UnitsCount;

    /// <summary>Создан новый юнит (нужно <see cref="ComponentManagmentEnemySpawn"/>).</summary>
    public static event Action<GameObject> EnemyObject;

    private ObjectPool<Enemy> _pool;
    private readonly List<Enemy> _units = new();

    private WaitForSeconds _spawnWait;
    private Coroutine _waveRoutine;
    private bool _isAttackTime;
    private bool _countReported;
    private Vector3 _nextSpawnPoint;

    private Camp_PathProvider PathProvider =>
        _pathProvider != null ? _pathProvider : (_pathProvider = GetComponent<Camp_PathProvider>());

    /// <summary>Сколько юнитов должно быть в лагере: здания × глобальный множитель.</summary>
    private int TargetCount =>
        _buildCount.Count * Mathf.Max(1, ComponentManagmentEnemySpawn.GlobalUnitsSpawnCount);

    private void Awake()
    {
        if (_spawnPoint == null || _spawnPoint.Length == 0)
            _spawnPoint = new[] { transform };

        // Ссылку в лагере не проставляют — оставляем тот же запасной вариант, что был раньше.
        if (_prefab == null)
            _prefab = Resources.Load<GameObject>("Prefabs/Tyler");
    }

    /// <summary>Создаёт пул при первой волне, когда глобальные настройки уже прочитаны.</summary>
    private void EnsurePool()
    {
        if (_pool != null) return;

        int capacity = Mathf.Max(8, TargetCount);

        _pool = new ObjectPool<Enemy>(
            createFunc: CreateUnit,
            actionOnGet: OnTakeFromPool,
            actionOnRelease: OnReturnToPool,
            actionOnDestroy: OnDestroyUnit,
            collectionCheck: false, // проверка двойного возврата не нужна, экономим аллокации
            defaultCapacity: capacity,
            maxSize: capacity * 2);
    }

    private void OnEnable()
    {
        Subscribe();

        _spawnWait = new WaitForSeconds(Mathf.Max(0.1f, ComponentManagmentEnemySpawn.GlobalSpawnDelay > 0f
            ? ComponentManagmentEnemySpawn.GlobalSpawnDelay
            : 1f)); // 1 с — значение из префаба, если System.prefab ещё не проснулся

        StartWave();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        _waveRoutine = null;
        Unsubscribe();
    }

    private void OnDestroy()
    {
        _pool?.Clear();
    }

    /// <summary>Добирает пул до нужного количества и сразу прячет новых юнитов.</summary>
    private void PrepareUnits()
    {
        EnsurePool();

        int missing = TargetCount - _units.Count;
        for (int i = 0; i < missing; i++)
        {
            _nextSpawnPoint = _spawnPoint[Random.Range(0, _spawnPoint.Length)].position;

            Enemy unit = _pool.Get();
            if (unit == null) continue;

            unit.gameObject.SetActive(false); // ждёт своей очереди в StartWave
            _units.Add(unit);
        }

        if (!_countReported && _units.Count > 0)
        {
            _countReported = true;
            UnitsCount?.Invoke(TargetCount);
        }
    }

    /// <summary>Готовит недостающих юнитов и включает их по одному с задержкой.</summary>
    private void StartWave()
    {
        if (!isActiveAndEnabled) return;

        // CalculateUnitCost лежит на System.prefab; в лагере ссылку не проставляют.
        if (_unitCalculate == null)
            _unitCalculate = FindFirstObjectByType<CalculateUnitCost>();

        // Добираем пул и регистрируем всех юнитов до первого тика,
        // чтобы UI успел посчитать длину волны.
        PrepareUnits();

        if (_waveRoutine != null)
            StopCoroutine(_waveRoutine);

        _waveRoutine = StartCoroutine(ActivateWave());
    }

    private IEnumerator ActivateWave()
    {
        // Как и раньше: во время штурма новые волны не выходят на сцену,
        // иначе бесконечный поток врагов не даст игроку передышки.
        if (_isAttackTime)
        {
            _waveRoutine = null;
            yield break;
        }

        for (int i = 0; i < _units.Count; i++)
        {
            Enemy unit = _units[i];
            if (unit == null) continue;

            unit.gameObject.SetActive(true);
            yield return _spawnWait;
        }

        _waveRoutine = null;
    }

    /// <summary>Создаёт один экземпляр. Вызывается пулом, когда запас пуст.</summary>
    private Enemy CreateUnit()
    {
        if (_prefab == null)
        {
            Debug.LogError($"{name}: не задан префаб юнита и нет Resources/Prefabs/Tyler", this);
            return null;
        }

        GameObject instance = Instantiate(_prefab, transform);
        Enemy enemy = instance.GetComponent<Enemy>();

        if (enemy == null)
        {
            Debug.LogError($"{name}: в префабе нет компонента Enemy", instance);
            Destroy(instance);
            return null;
        }

        enemy.Health.Died += HandleUnitDied;
        EnemyObject?.Invoke(instance);
        instance.SetActive(false);
        return enemy;
    }

    private void OnTakeFromPool(Enemy unit)
    {
        if (unit == null) return;

        // Агент в этот момент выключен, поэтому позицию можно менять безопасно.
        unit.transform.SetPositionAndRotation(_nextSpawnPoint, Quaternion.identity);
        unit.transform.localScale = new Vector3(
            Random.Range(0.3f, 0.6f),
            Random.Range(0.3f, 0.7f),
            Random.Range(0.3f, 0.6f));

        unit.gameObject.SetActive(true);
        unit.Initialize(PathProvider);
    }

    private void OnReturnToPool(Enemy unit)
    {
        if (unit == null) return;

        unit.transform.SetParent(transform, false);
        unit.gameObject.SetActive(false);
    }

    private static void OnDestroyUnit(Enemy unit)
    {
        if (unit != null) Destroy(unit.gameObject);
    }

    /// <summary>Юнит окончательно умер: снимаем с волны и возвращаем в пул.</summary>
    private void HandleUnitDied(Enemy_Health health)
    {
        Enemy enemy = health.GetComponent<Enemy>();
        if (enemy == null) return;

        _units.Remove(enemy);

        // Цену убийства отдаём только во время штурма — как было раньше.
        if (_isAttackTime && _unitCalculate != null)
            EventBus.SendEnemyKill(_unitCalculate.GetUnitCost());

        _pool.Release(enemy);
    }

    private void GetAttackTime(bool attack) => _isAttackTime = attack;

    private void Subscribe()
    {
        UI_SkeletonTimer.UpdateWavesCount += StartWave;
        UI_SkeletonTimer.IsAttackTime += GetAttackTime;
    }

    private void Unsubscribe()
    {
        UI_SkeletonTimer.UpdateWavesCount -= StartWave;
        UI_SkeletonTimer.IsAttackTime -= GetAttackTime;
    }
}
