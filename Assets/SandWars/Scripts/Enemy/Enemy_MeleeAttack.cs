using System;
using System.Collections.Generic;
using UnityEngine;

public class Enemy_MeleeAttack : MonoBehaviour
{
    [SerializeField] private List<Collider> _listCollider = new();
    [SerializeField] private int _damage;
    [SerializeField] private float _attackSpeed = 1.5f;
    private float _tickAS;
    [Header("Layer interaction")]
    [SerializeField] private bool _considerObstacles;
    [SerializeField] private LayerMask _obstacleLayerMask;
    [SerializeField] private LayerMask _searchLayerMask;
    

    public static event Action OnEnemyAttack;

    private void Start()
    {
        TimeTickSystem.OnTick += AttackUpdate;
        _listCollider ??= new();
    }

    private void AttackUpdate(TimeTickSystem.OnTickEventArgs args)
    {
        if (_listCollider.Count > 0)
        {
            if (_tickAS >= _attackSpeed)
            {
                Attack();
                _tickAS = 0;
            }
            if (_tickAS < _attackSpeed)
            {
                _tickAS += .1f;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if ((_searchLayerMask.value & (1 << other.gameObject.layer)) != 0)
            _listCollider.Add(other);
        
    }
    private void OnTriggerExit(Collider other)
    {
        if ((_searchLayerMask.value & (1 << other.gameObject.layer)) != 0)
            _listCollider.Remove(other);
    }

    public void TryAttackListMember()
    {
        for (int i = 0; i < _listCollider.Count; i++)
        {
            if (_listCollider[i].TryGetComponent(out IDamagable damage) == false)
                continue;

            if (_considerObstacles)
            {
                var startPointPosition = transform.position;
                var colliderPosition = _listCollider[i].transform.position;
                var hasObstacle = Physics.Linecast(startPointPosition, end: colliderPosition, _obstacleLayerMask.value);

                if (hasObstacle)
                    continue;
            }
            
            damage.ApplyDamage(_damage);
        }
    }

    private void Attack()
    {
        OnEnemyAttack?.Invoke();
    }

}
