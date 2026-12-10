using System;
using UnityEngine;

/// <summary>
/// Реакция лагеря на урон: если по кому-то из юнитов попали,
/// лагерь ищет игрока рядом с точкой сбора и отправляет юнитов к нему.
/// </summary>
public class Camp_OverlapCast : MonoBehaviour
{
    [Header("Overlap search")]
    [SerializeField] private Transform _overlapStartPoint;
    [SerializeField] private Transform _collectionPoint;
    [SerializeField, Min(0f)] private float _sphereRadius = 15f;
    [SerializeField] private Vector3 _offset;
    [SerializeField] private LayerMask _searchLayerMask;
    [SerializeField] private QueryTriggerInteraction _queryTriggerInteraction;
    [SerializeField] private DrawGizmosType _drawGizmosType;
    [SerializeField] private Color _gizmosColor = Color.cyan;
    [SerializeField] private Collider[] _overlapResults = new Collider[1];
    [SerializeField, Tooltip("Время для поиска игрока на территории лагеря")] private float _time;

    private int _overlapResultsCount;
    private bool _isAttackTime;
    private bool _searching;

    public static event Action<Vector3> FindPosition;

    private void OnEnable()
    {
        // Раньше подписка шла на событие экземпляра как на статическое (ошибка компиляции).
        Enemy_Health.AnyDamaged += CastOverlap;
        UI_SkeletonTimer.IsAttackTime += GetAttackTime;
    }

    private void OnDisable()
    {
        Enemy_Health.AnyDamaged -= CastOverlap;
        UI_SkeletonTimer.IsAttackTime -= GetAttackTime;

        if (_searching)
        {
            TimeTickSystem.OnTick -= TimeUpdate;
            _searching = false;
        }
    }

    private void GetAttackTime(bool attack) => _isAttackTime = attack;

    private void CastOverlap(Enemy_Health health, int damage)
    {
        if (damage <= 0) return;

        _time = 10;

        // Не подписываемся повторно: иначе TimeUpdate вызывался бы несколько раз за тик.
        if (_isAttackTime || _searching) return;

        _searching = true;
        TimeTickSystem.OnTick += TimeUpdate;
    }

    private void TimeUpdate(TimeTickSystem.OnTickEventArgs e)
    {
        if (TryFindEnemies())
            TryMoveToEnemies();
        else
            CheckTime();
    }

    private void CheckTime()
    {
        _time -= Time.deltaTime;

        if (_time > 0) return;

        FindPosition?.Invoke(_collectionPoint.position);
        TimeTickSystem.OnTick -= TimeUpdate;
        _searching = false;
    }

    /// <summary>Спрашиваем у сферы, коснулся ли её кто-то.</summary>
    private bool TryFindEnemies()
    {
        Vector3 position = _overlapStartPoint.TransformPoint(_offset);
        _overlapResultsCount = OverlapSphere(position);
        return _overlapResultsCount > 0;
    }

    /// <summary>Ищем в списке коснувшихся нужные компоненты и отдаём их позиции.</summary>
    private void TryMoveToEnemies()
    {
        for (int i = 0; i < _overlapResultsCount; i++)
        {
            if (_overlapResults[i].TryGetComponent(out CharacterController controller) == false)
                continue;

            FindPosition?.Invoke(controller.transform.position);
        }
    }

    /// <summary>Кастуем сферу в мире, чтобы найти коллайдеры рядом.</summary>
    private int OverlapSphere(Vector3 position)
    {
        return Physics.OverlapSphereNonAlloc(
            position,
            _sphereRadius,
            _overlapResults,
            _searchLayerMask.value,
            _queryTriggerInteraction);
    }

#if UNITY_EDITOR
    private void OnDrawGizmos() => TryDrawGizmos(DrawGizmosType.Always);

    private void OnDrawGizmosSelected() => TryDrawGizmos(DrawGizmosType.OnSelected);

    private void TryDrawGizmos(DrawGizmosType requiredType)
    {
        if (_drawGizmosType != requiredType) return;
        if (_overlapStartPoint == null) return;

        Gizmos.matrix = _overlapStartPoint.localToWorldMatrix;
        Gizmos.color = _gizmosColor;

        Gizmos.DrawSphere(_offset, _sphereRadius);
    }
#endif
}
