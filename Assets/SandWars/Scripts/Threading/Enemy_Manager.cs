using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Jobs;

/// <summary>
/// Экспериментальный прототип толпы на Burst/Jobs.
/// <para>
/// В самой игре НЕ используется: боевые юниты ходят через <see cref="Enemy_Navigation"/>
/// и общий путь лагеря. Файл оставлен как демонстрация работы с
/// <see cref="TransformAccessArray"/> и spatial hash.
/// </para>
/// </summary>
public class Enemy_Manager : MonoBehaviour
{
    [SerializeField, Min(1)] private int _spawnCount;
    [SerializeField] private int _activeUnit = 0;
    [Header("Скорость юнитов")]
    [SerializeField] private float _velocity;
    [SerializeField, Tooltip("Множитель скорости для усиления отталкивания")] private float _velocityMultiplier;
    [SerializeField] private List<Transform> _spawnPoint;
    [SerializeField] private GameObject _prefab;
    [SerializeField] private string _name; //for prot
    [SerializeField] private Transform _targetPoint;
    [SerializeField, Header("Радиус, внутри которого юниты отталкиваются")] private float _separationRadius = 1.5f;
    [SerializeField, Header("Размер ячейки сетки (Должен быть >= Separation Radius * 2)")] private float _cellSize = 3f;
    [SerializeField, Header("FOR DEBBUGING выбор активировать юнитов по времени по одному или циклом всех")] private bool _spawnInCycle = false;

    private Enemy _enemy;
    private ObjectPool<Enemy> _pool;

    [SerializeField] private float _tickInterval = 1f;
    private float _tickTimer;

    //после этой строчки для меня бога нет
    private NativeParallelMultiHashMap<int, int> _spatialGrid;

    private NativeArray<float3> _posBufferA;
    private NativeArray<float3> _posBufferB;

    private TransformAccessArray _transformAccessArray;
    private Transform[] _unitTransforms;

    private bool _useAAsInput = true;

    private void Awake()
    {
        InitializeDataThreads();
    }
    void Start()
    {
        if (_velocity <= 0) throw new ArgumentOutOfRangeException(nameof(_velocity));

        if (_spawnInCycle) SpawnUnitsCycle();
    }

    void Update()
    {
        if (!_spawnInCycle && _activeUnit < _spawnCount)
            SpawnUnits();

        ThreadsMath();
    }

    /// <summary>
    /// Spawn in cycle, for tests
    /// </summary>
    private void SpawnUnitsCycle()
    {
        for (int i = 0; i < _spawnCount; i++)
        {
            FillArray(i, _pool.Get());
        }
    }
    /// <summary>
    /// Based on time
    /// </summary>
    private void SpawnUnits()
    {
        _tickTimer += Time.deltaTime;
        if (_tickTimer < _tickInterval) return;
        _tickTimer -= _tickInterval;
        FillArray(_activeUnit, _pool.Get());
        _activeUnit++;
    }

    private void FillArray(int index, Enemy unit)
    {
        //
        var point = _spawnPoint[UnityEngine.Random.Range(0, _spawnPoint.Count)].position;
        unit.transform.position = point;
        _unitTransforms[index] = unit.transform;
        _posBufferA[index] = point;
        _posBufferB[index] = point;
        _transformAccessArray.Add(_unitTransforms[index]);
    }
    private void InitializeDataThreads()
    {
        if (_cellSize < _separationRadius * 2) _cellSize = _separationRadius * 2;
        // от _spawnCount зависят все размерности массивов,
        // поэтому то мы и перемножаем его на количество точке спавна,
        // потому что значение _spawnCount является одинаковым для всех точек спавна в лагере
        _spawnCount *= _spawnPoint.Count;

        _spatialGrid = new NativeParallelMultiHashMap<int, int>(_spawnCount * 12, Allocator.Domain);
        _unitTransforms = new Transform[_spawnCount];
        _posBufferA = new NativeArray<float3>(_spawnCount, Allocator.Domain);
        _posBufferB = new NativeArray<float3>(_spawnCount, Allocator.Domain);

        _prefab = Resources.Load<GameObject>($"{_name}");
        _enemy = _prefab.GetComponent<Enemy>();

        // UnityEngine.Pool вместо самописного ObjectPool
        _pool = new ObjectPool<Enemy>(
            createFunc: () => Instantiate(_enemy, transform),
            actionOnRelease: unit => unit.gameObject.SetActive(false),
            actionOnDestroy: unit => Destroy(unit.gameObject),
            collectionCheck: false,
            defaultCapacity: _spawnCount,
            maxSize: _spawnCount);

        _transformAccessArray = new TransformAccessArray(_spawnCount);
    }
    private void ThreadsMath()
    {
        if (_transformAccessArray.isCreated != true) return;

        _spatialGrid.Clear();
        // переключаем буферы, чтобы можно было в потоках сразу и писать, и читать
        NativeArray<float3> inputPos = _useAAsInput ? _posBufferA : _posBufferB;
        NativeArray<float3> outputPos = _useAAsInput ? _posBufferB : _posBufferA;
        // создаём многопоточные структурки и передаём туда данные и так по кругу
        // создание сетки из юнитов
        var buildGrid = new Enemy_BuildGrid()
        {
            Positions = inputPos,
            GridWriter = _spatialGrid.AsParallelWriter(),
            CellSize = _cellSize
        };
        // структурка для расчёта позиций по сетке
        var moveJob = new Enemy_MoveJob()
        {
            InputPositions = inputPos,
            OutputPositions = outputPos,
            Grid = _spatialGrid, // Читаем из грида
            CellSize = _cellSize,
            TargetPoint = new float3(_targetPoint.position),
            Speed = _velocity,
            SpeedMultiplier = _velocityMultiplier,
            SeparationRadius = _separationRadius,
            DeltaTime = Time.deltaTime,
            RandomSeed = (uint)Time.frameCount
        };

        var buildHandle = buildGrid.Schedule(inputPos.Length, 64);
        var moveHandle = moveJob.Schedule(_transformAccessArray, buildHandle);
        moveHandle.Complete();

        _useAAsInput = !_useAAsInput; // завершили расчёты - переключили буфер
    }
    private void OnDestroy()
    {
        // уничтожаем все многопоточные структуры данных, иначе утечка памяти
        _pool?.Clear();
        _spatialGrid.Dispose();
        _posBufferA.Dispose();
        _posBufferB.Dispose();
        _transformAccessArray.Dispose();
    }
    private void OnGUI()
    {
        int fps = (int)(1 / Time.unscaledDeltaTime);
        GUI.Label(new Rect(5, 5, 200, 50), fps.ToString("F2") + "FPS");
        GUI.Label(new Rect(5, 30, 200, 50), "Active units now: " + _activeUnit.ToString());
    }
}
