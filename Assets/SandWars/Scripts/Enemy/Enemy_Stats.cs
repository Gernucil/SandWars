using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Enemy_Stats : Enemy, IDamagable
{
    [Header("Units health stats")]
    [SerializeField] private int _unitMaxHP;
    [SerializeField] private int _unitCurrentHP;
    [Header("Units move speed stats")]
    [SerializeField] private float _unitSpeed = 5f;
    [SerializeField] private float _unitAngularSpeed = 270f;
    [SerializeField] private float _unitAcceleration = 15f;
    [Header("Needed components")]
    [SerializeField] private SkinnedMeshRenderer _aliveSkeletonMeshRenderer;
    [SerializeField] private List<ParticleSystem> _particle;
    [SerializeField] private BoxCollider _boxCollider;
    [Header("Unit Cost")]
    [SerializeField] private float _unitCost;
    /////////////////////////////////////////
    public static event Action<GameObject> ObjectDisabled;
    public static event Action<int> GetDamage;
    public static event Action<bool> IsDead;

    private CalculateUnitCost _unitCalculates;
    private bool IsAttackTime;

    public void Links(CalculateUnitCost _unitCalculate)
    {
        _unitCalculates = _unitCalculate;
    }

    private void Awake()
    {
        _boxCollider = GetComponent<BoxCollider>();
        _agent = GetComponent<NavMeshAgent>();
        _agent.speed = _unitSpeed;
        _agent.angularSpeed = _unitAngularSpeed;
        _agent.acceleration = _unitAcceleration;
    }

    public void ApplyDamage(int damage)
    {
        _unitCurrentHP -= damage;
        GetDamage?.Invoke(damage);
        if (_unitCurrentHP <= 0)
        {
            ObjectDisabled?.Invoke(gameObject);
            for (int i = 0; i < _particle.Count; i++)
            {
                _particle[i].Play();
            }
            Death();                        
        }            
    }

    private void Death()
    {
        transform.position = transform.parent.position;
        _agent.isStopped = true;
        _boxCollider.enabled = false;
        _aliveSkeletonMeshRenderer.enabled = false;
        
        IsDead?.Invoke(false);
        gameObject.SetActive(false);
        
        if (IsAttackTime)
        {
            SendUnitCost();
        }
        EventBus.SendDeadGameObject(this);
    }

    private void GetAttackTimeValue(bool attack) 
    {
        IsAttackTime = attack;
    }

    private void SendUnitCost()
    {
        _unitCost = _unitCalculates.GetUnitCost();
        EventBus.SendEnemyKill(_unitCost);
    }
    
    private void OnEnable()
    {
        _unitCurrentHP = _unitMaxHP;
        _boxCollider.enabled = true;
        _aliveSkeletonMeshRenderer.enabled = true;
        IsDead?.Invoke(true);
        UI_SkeletonTimer.IsAttackTime += GetAttackTimeValue;
    }

    private void OnDisable()
    {
        _agent.enabled = false;
        UI_SkeletonTimer.IsAttackTime -= GetAttackTimeValue;
    }
}
