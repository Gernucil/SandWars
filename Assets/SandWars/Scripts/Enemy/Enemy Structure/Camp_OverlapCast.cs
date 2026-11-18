using System;
using UnityEngine;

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

    public static event Action<Vector3> FindPosition;

    private void OnEnable()
    {
        Enemy_Stats.GetDamage += CastOverlap;
    }
    private void CastOverlap(int damage)
    {
        if (damage > 0)
        {
            _time = 10;
            if (_isAttackTime == false)
            {
                TimeTickSystem.OnTick += TimeUpdate;
            }
        }
    }
    private void TimeUpdate(TimeTickSystem.OnTickEventArgs e)
    {
        if (TryFindEnemies())
        {
            TryMoveToEnemies();
        }
        else CheckTime();
    }
    private void CheckTime()
    {
        _time -= Time.deltaTime;
        
        if (_time <= 0)
        {
            FindPosition?.Invoke(_collectionPoint.position);
            TimeTickSystem.OnTick -= TimeUpdate;
        }
    }
    private bool TryFindEnemies() // спрашиваем у сферы коснулся ли её кто-то и передаём результат в переменную
    {
        var position = _overlapStartPoint.TransformPoint(_offset);

        _overlapResultsCount = OverlapSphere(position);

        return _overlapResultsCount > 0;
    }
    private void TryMoveToEnemies() // ищем в списке коснувшихся сферы нужные нам компоненты, чтобы обратиться к ним
    {
        for (int i = 0; i < _overlapResultsCount; i++)
        {
            if (_overlapResults[i].TryGetComponent(out CharacterController controller) == false)
                continue;
            FindPosition?.Invoke(controller.transform.position);
        }
    }
    private int OverlapSphere(Vector3 position) //кастуем сферу в мире, чтобы обнаружить касающихся сферы коллайдеры
    {
        return Physics.OverlapSphereNonAlloc(position, radius: _sphereRadius, _overlapResults, _searchLayerMask.value, _queryTriggerInteraction);
    }
#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        TryDrawGizmos(DrawGizmosType.Always);
    }
    private void OnDrawGizmosSelected()
    {
        TryDrawGizmos(DrawGizmosType.OnSelected);
    }
    private void TryDrawGizmos(DrawGizmosType requiredType)
    {
        if (_drawGizmosType != requiredType)
            return;
        if (_overlapStartPoint == null)
            return;

        Gizmos.matrix = _overlapStartPoint.localToWorldMatrix;
        Gizmos.color = _gizmosColor;

        Gizmos.DrawSphere(_offset, _sphereRadius);
    }
#endif
}
