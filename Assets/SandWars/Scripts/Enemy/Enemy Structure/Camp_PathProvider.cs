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
    [Tooltip("Радиус поиска ближайшей точки NavMesh вокруг цели и лагеря")]
    [SerializeField] private float _sampleDistance = 5f;

    [Tooltip("Изменение цели меньше этого (в метрах) игнорируется, чтобы не пересчитывать путь каждый тик")]
    [SerializeField] private float _targetTolerance = 0.5f;

    private readonly NavMeshPath _path = new();
    private readonly List<Vector3> _corners = new();

    private Vector3 _target;
    private bool _hasTarget;

    /// <summary>Готовые углы общего маршрута от лагеря к цели.</summary>
    public IReadOnlyList<Vector3> Corners => _corners;

    /// <summary>Маршрут пересчитан — юнитам нужно взять новые углы.</summary>
    public event Action PathUpdated;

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

        Vector3 start = NavMesh.SamplePosition(transform.position, out NavMeshHit startHit, _sampleDistance, NavMesh.AllAreas)
            ? startHit.position
            : transform.position;

        // Считаем путь без агента: одна общая нитка на всех.
        if (NavMesh.CalculatePath(start, targetHit.position, NavMesh.AllAreas, _path)
            && _path.corners.Length > 0)
        {
            _corners.AddRange(_path.corners);
        }

        PathUpdated?.Invoke();
    }
}
