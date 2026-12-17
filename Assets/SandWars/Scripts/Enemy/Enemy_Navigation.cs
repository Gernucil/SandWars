using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Движение юнита по NavMesh: получает общую цель лагеря и сам идёт по ней.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[DisallowMultipleComponent]
public class Enemy_Navigation : MonoBehaviour
{
    [Header("Параметры агента")]
    [SerializeField] private float _speed = 25f;
    [SerializeField] private float _angularSpeed = 270f;
    [SerializeField] private float _acceleration = 50f;

    [Tooltip("Допуск прибытия к цели: на таком расстоянии движение считается законченным")]
    [SerializeField] private float _cornerReachDistance = 1f;

    [Tooltip("Радиус поиска NavMesh, если юнит появился выше или ниже сетки")]
    [SerializeField] private float _navMeshSnapDistance = 20f;

    private NavMeshAgent _agent;
    private Rigidbody _rigidbody;
    private Camp_PathProvider _pathProvider;
    private bool _hasDestination;

    // стоп-дистанция из префаба — возвращаем её агенту, чтобы остановился там же, где раньше
    private float _finalStoppingDistance;

    /// <summary>Скорость агента — для анимации ходьбы.</summary>
    public float Velocity => _agent != null && _agent.enabled ? _agent.velocity.magnitude : 0f;

    /// <summary>Есть ли сейчас активная цель.</summary>
    public bool HasDestination => _hasDestination;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _rigidbody = GetComponent<Rigidbody>();

        // запоминаем значение из префаба до того, как начнём его менять
        if (_agent != null)
            _finalStoppingDistance = _agent.stoppingDistance;

        ApplySettings();
    }

    private void OnEnable()
    {
        if (_agent == null) _agent = GetComponent<NavMeshAgent>();
        if (_agent == null) return;

        // агент в префабе выключен. Включаем его только если юнит уже стоит у NavMesh;
        // юнита из пула в корне лагеря включит спавнер через RebuildAgent
        if (NavMesh.SamplePosition(transform.position, out _, 2f, NavMesh.AllAreas))
        {
            SnapToNavMesh();
            _agent.enabled = true;

            if (!_agent.isOnNavMesh)
                _agent.Warp(transform.position);
        }

        if (_rigidbody != null) _rigidbody.useGravity = true;

        if (_pathProvider != null)
        {
            // OnDisable отписал — при выдаче из пула подписываемся снова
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
            // isStopped можно ставить только агенту на NavMesh, иначе Unity ругается
            if (_agent.enabled && _agent.isOnNavMesh)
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

        // ждём только конца маршрута: промежуточные углы агент проходит сам
        float reach = _cornerReachDistance + _finalStoppingDistance;
        if (_agent.remainingDistance > reach) return;

        _hasDestination = false;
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

        if (_agent.enabled && _agent.isOnNavMesh)
        {
            _agent.isStopped = true;
            _agent.ResetPath();
        }

        _hasDestination = false;
    }

    /// <summary>Снова разрешает движение (возврат из пула).</summary>
    public void Resume()
    {
        if (_agent == null) _agent = GetComponent<NavMeshAgent>();
        if (_agent == null) return;

        // Enemy_Health зовёт это из своего OnEnable раньше нас. Если юнит из пула ещё в корне лагеря,
        // агента включит спавнер через RebuildAgent
        if (!NavMesh.SamplePosition(transform.position, out _, 2f, NavMesh.AllAreas))
        {
            _hasDestination = false;
            return;
        }

        SnapToNavMesh();
        _agent.enabled = true;

        // isStopped только для агента на NavMesh, как и в Stop
        if (_agent.isOnNavMesh)
            _agent.isStopped = false;

        if (_pathProvider != null) RefreshPath();
    }

    /// <summary>Ставит цель заново: путь пересчитали или юнит только что появился.</summary>
    private void RefreshPath()
    {
        if (_pathProvider == null) return;

        var corners = _pathProvider.Corners;
        if (corners == null || corners.Count == 0)
        {
            _hasDestination = false;
            return;
        }

        // последний угол — сама цель (её уже прижали к NavMesh)
        SetDestination(corners[corners.Count - 1]);
    }

    private void SetDestination(Vector3 target)
    {
        if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh)
        {
            _hasDestination = false;
            return;
        }

        _agent.stoppingDistance = _finalStoppingDistance;
        _hasDestination = _agent.SetDestination(target);
    }

    private void ApplySettings()
    {
        if (_agent == null) return;

        _agent.speed = _speed;
        _agent.angularSpeed = _angularSpeed;
        _agent.acceleration = _acceleration;
    }

    /// <summary>Пересоздаёт агента после переноса юнита — иначе включённый агент мог не встать на NavMesh.</summary>
    public void RebuildAgent()
    {
        if (_agent == null) _agent = GetComponent<NavMeshAgent>();
        if (_agent == null) return;

        _agent.enabled = false;
        SnapToNavMesh();
        _agent.enabled = true;

        if (!_agent.isOnNavMesh)
            _agent.Warp(transform.position);

        if (_pathProvider != null)
            RefreshPath();
    }

    /// <summary>Ставит объект на ближайшую точку NavMesh перед включением агента.</summary>
    private void SnapToNavMesh()
    {
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, _navMeshSnapDistance, NavMesh.AllAreas))
            transform.position = hit.position;
    }
}
