using System;
using UnityEngine;

[RequireComponent(typeof(Tower_SearchTarget))]
public class Tower_Archer : Tower_BaseAttack
{
    //поля в базовом классе статов
    //_towerDamage
    //_attackRadius
    //_attackSpeed
    //_rotationSpeed
    [Header("Local components")]
    [SerializeField] private Transform _startPoint;
    [SerializeField] private Transform _crossbow;
    [SerializeField] private LayerMask _layerMask;
    [SerializeField] private QueryTriggerInteraction _interaction;
    private const float _timeTick = .1f;
    [SerializeField] private float _time;
    
    private void TickUpdate(TimeTickSystem.OnTickEventArgs args)
    {
        PerformAttack();
    }

    protected override void PerformAttack()
    {
        if (_time < _attackSpeed) _time += _timeTick;
        if (_time >= _attackSpeed)
        {
            Ray ray = new(origin: _startPoint.position, _startPoint.forward);
            if (Physics.Raycast(ray, out RaycastHit hitInfo, _attackRadius, _layerMask, _interaction))
            {
                if (hitInfo.collider.TryGetComponent(out IDamagable damagable) != false)
                    damagable.ApplyDamage(_towerDamage);
                else return;
                _time = 0;
            }
        }
    }

    private void RotateTower(Tower_SearchTarget obj,Vector3 enemyPosition)
    {
        if (obj.gameObject == gameObject)
        {
            Rotator.LookAtEnemy(enemyPosition, _crossbow, _rotationSpeed);
        }
    }
    /*private static void DrawRay(Ray ray, Vector3 hitPosition, float distance)
    {
        const float hitPointRadius = 1f;
        Gizmos.DrawRay(ray.origin, ray.direction * distance);
        Gizmos.DrawSphere(hitPosition, hitPointRadius);
    }

    private void OnDrawGizmos()
    {
        ray = new Ray(origin: _startPoint.position, _startPoint.forward);
        DrawRay(ray, hitInfo.point, _attackRadius);
    }*/

    private void Start()
    {
        _time = _attackSpeed;
        Subscribe();
    }
    private void OnDisable()
    {
        Unsubscribe();
    }
    private void OnDestroy()
    {
        Unsubscribe();
    }
    private void Subscribe()
    {
        TimeTickSystem.OnTick += TickUpdate;
        EventBus.OnEnemyDetected += RotateTower;
    }
    private void Unsubscribe()
    {
        TimeTickSystem.OnTick -= TickUpdate;
        EventBus.OnEnemyDetected -= RotateTower;
    }

}
