using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Движение юнита через <see cref="NavMeshAgent"/>.
/// <para>
/// Путь считает <see cref="Camp_PathProvider"/> — один раз на весь лагерь.
/// Этот компонент только ведёт агента по готовым углам, поэтому пересчётов
/// пути на каждого юнита нет.
/// </para>
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[DisallowMultipleComponent]
public class Enemy_Navigation : MonoBehaviour
{
    [Header("Параметры агента")]
    [SerializeField] private float _speed = 25f;
    [SerializeField] private float _angularSpeed = 270f;
    [SerializeField] private float _acceleration = 50f;

    [Tooltip("Запас расстояния, на котором считаем угол достигнутым")]
    [SerializeField] private float _cornerReachDistance = 1f;

    private NavMeshAgent _agent;
    private Rigidbody _rigidbody;
    private Camp_PathProvider _pathProvider;
    private int _cornerIndex;
    private bool _hasDestination;

    /// <summary>Текущая скорость агента — для анимации ходьбы.</summary>
    public float Velocity => _agent != null && _agent.enabled ? _agent.velocity.magnitude : 0f;

    /// <summary>Есть ли сейчас активная точка назначения.</summary>
    public bool HasDestination => _hasDestination;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _rigidbody = GetComponent<Rigidbody>();
        ApplySettings();
    }

    private void OnEnable()
    {
        if (_agent == null) _agent = GetComponent<NavMeshAgent>();
        if (_agent == null) return;

        // В префабе агент выключен: включаем, когда объект реально появился в сцене.
        _agent.enabled = true;
        if (!_agent.isOnNavMesh)
            _agent.Warp(transform.position);

        if (_rigidbody != null) _rigidbody.useGravity = true;

        if (_pathProvider != null)
        {
            // OnDisable отписал нас — при повторной выдаче из пула подписываемся снова.
            _pathProvider.PathUpdated -= RefreshPath;
            _pathProvider.PathUpdated += RefreshPath;
            RefreshPath();
        }
    }

    private void OnDisable()
    {
        if (_pathProvider != null)
            _pathProvider.PathUpdated -= RefreshPath;

        if (_agent != null)
        {
            _agent.isStopped = true;
            _agent.enabled = false;
        }

        if (_rigidbody != null) _rigidbody.useGravity = false;
        _hasDestination = false;
    }

    private void Update()
    {
        if (!_hasDestination || _agent == null || !_agent.enabled || !_agent.isOnNavMesh) return;
        if (_agent.pathPending) return;
        if (_pathProvider == null) { _hasDestination = false; return; }

        var corners = _pathProvider.Corners;
        if (corners == null || corners.Count == 0) { _hasDestination = false; return; }

        bool isLastCorner = _cornerIndex >= corners.Count - 1;

        // Для промежуточных углов хватает собственного допуска. На последнем
        // добавляем stoppingDistance агента, чтобы юнит остановился там же,
        // где останавливался до рефакторинга (10 м от цели в префабе).
        float reach = _cornerReachDistance + (isLastCorner ? _agent.stoppingDistance : 0f);
        if (_agent.remainingDistance > reach) return;

        if (isLastCorner)
        {
            _hasDestination = false; // дошли до последнего угла
            return;
        }

        SetCorner(_cornerIndex + 1);
    }

    /// <summary>Подписывает юнита на маршрут лагеря. Вызывается при выдаче из пула.</summary>
    public void Initialize(Camp_PathProvider pathProvider)
    {
        if (_pathProvider != null)
            _pathProvider.PathUpdated -= RefreshPath;

        _pathProvider = pathProvider;

        if (_pathProvider == null) return;

        _pathProvider.PathUpdated += RefreshPath;
        RefreshPath();
    }

    /// <summary>Останавливает агента (смерть).</summary>
    public void Stop()
    {
        if (_agent == null) return;

        _agent.isStopped = true;
        _agent.ResetPath();
        _hasDestination = false;
    }

    /// <summary>Снова разрешает движение (возврат из пула).</summary>
    public void Resume()
    {
        if (_agent == null) _agent = GetComponent<NavMeshAgent>();
        if (_agent == null) return;

        _agent.enabled = true;
        _agent.isStopped = false;

        if (_pathProvider != null) RefreshPath();
    }

    /// <summary>Берёт новые углы маршрута и стартует с ближайшего.</summary>
    private void RefreshPath()
    {
        if (_pathProvider == null) return;

        var corners = _pathProvider.Corners;
        if (corners == null || corners.Count == 0)
        {
            _hasDestination = false;
            return;
        }

        SetCorner(FindClosestCorner(corners));
    }

    private void SetCorner(int index)
    {
        if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh)
        {
            _hasDestination = false;
            return;
        }

        var corners = _pathProvider.Corners;
        if (index < 0 || index >= corners.Count)
        {
            _hasDestination = false;
            return;
        }

        _cornerIndex = index;
        _hasDestination = _agent.SetDestination(corners[index]);
    }

    /// <summary>
    /// Юнит мог появиться в стороне от маршрута: начинаем с ближайшего угла,
    /// а не с самого первого.
    /// </summary>
    private int FindClosestCorner(IReadOnlyList<Vector3> corners)
    {
        int best = 0;
        float bestDistance = float.MaxValue;
        Vector3 position = transform.position;

        for (int i = 0; i < corners.Count; i++)
        {
            float distance = (corners[i] - position).sqrMagnitude;
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            best = i;
        }

        return best;
    }

    private void ApplySettings()
    {
        if (_agent == null) return;

        _agent.speed = _speed;
        _agent.angularSpeed = _angularSpeed;
        _agent.acceleration = _acceleration;
    }
}
