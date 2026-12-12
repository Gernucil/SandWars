using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Один маршрут на весь лагерь.
/// <para>
/// Путь пересчитывается только при смене цели, а не для каждого юнита.
/// Юниты читают готовые углы и ведут по ним свой <see cref="NavMeshAgent"/>.
/// Это и есть «расчёт пути один раз для всех».
/// </para>
/// </summary>
[DisallowMultipleComponent]
public class Camp_PathProvider : MonoBehaviour
{
    [Tooltip("Радиус поиска ближайшей точки NavMesh вокруг цели и старта")]
    [SerializeField] private float _sampleDistance = 20f;

    [Tooltip("Изменение цели меньше этого (в метрах) игнорируется, чтобы не пересчитывать путь каждый тик")]
    [SerializeField] private float _targetTolerance = 0.5f;

    [Tooltip("Точка старта маршрута. Если пусто — берётся EnemyCollectionPoint лагеря")]
    [SerializeField] private Transform _startPoint;

    private NavMeshPath _path;
    private readonly List<Vector3> _corners = new();

    private Vector3 _target;
    private bool _hasTarget;

    /// <summary>Готовые углы общего маршрута от лагеря к цели.</summary>
    public IReadOnlyList<Vector3> Corners => _corners;

    /// <summary>Маршрут пересчитан — юнитам нужно взять новые углы.</summary>
    public event Action PathUpdated;

    private void Awake()
    {
        // NavMeshPath нельзя создавать в инициализаторе поля: Unity бросает
        // UnityException при импорте MonoBehaviour и префаб ломается.
        _path = new();

        // Корень лагеря висит над землёй и внутри стен, поэтому маршрут
        // строим от точки сбора — туда же стягивается вся волна.
        if (_startPoint == null)
            _startPoint = transform.Find("EnemyCollectionPoint");
    }

    /// <summary>
    /// Задаёт цель для всех юнитов лагеря.
    /// Повторный вызов с той же целью ничего не пересчитывает.
    /// </summary>
    public void SetTarget(Vector3 target)
    {
        if (_hasTarget && (target - _target).sqrMagnitude < _targetTolerance * _targetTolerance)
            return;

        _target = target;
        _hasTarget = true;
        Recalculate();
    }

    private void Recalculate()
    {
        _corners.Clear();

        if (!NavMesh.SamplePosition(_target, out NavMeshHit targetHit, _sampleDistance, NavMesh.AllAreas))
            return; // цели нет на NavMesh — юниты останутся на месте

        Vector3 startOrigin = _startPoint != null ? _startPoint.position : transform.position;
        Vector3 start = NavMesh.SamplePosition(startOrigin, out NavMeshHit startHit, _sampleDistance, NavMesh.AllAreas)
            ? startHit.position
            : startOrigin;

        // Считаем путь без агента: одна общая нитка на всех.
        if (NavMesh.CalculatePath(start, targetHit.position, NavMesh.AllAreas, _path)
            && _path.corners.Length > 0)
        {
            _corners.AddRange(_path.corners);

            // Частичный путь обрывается на последней достижимой точке: это бывает
            // на стыке двух областей NavMesh, соединённых NavMeshLink. Добавляем
            // настоящую цель последним углом, чтобы агент достроил остаток сам.
            if (_path.status != NavMeshPathStatus.PathComplete)
                _corners.Add(targetHit.position);
        }

        PathUpdated?.Invoke();
    }
}
