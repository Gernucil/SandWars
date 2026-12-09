using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class Tower_SearchTarget : Trigger
{
    public static Tower_SearchTarget instance;
    [Header("Trigger components")]
    [SerializeField] private SphereCollider _trigger;
    [SerializeField] private float _triggerRadius;
    [SerializeField] private List<Transform> _enemyList;
    public Action<Tower_SearchTarget, Vector3> EnemyInRadius;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
    }

    private void Start()
    {
        _enemyList = new List<Transform>();
        _trigger = GetComponent<SphereCollider>();
        _trigger.radius = _triggerRadius;
        EventBus.IsEnemyDead += DeleteEnemyFromList;
    }

    private void Update()
    {
        //Cleaning.CleanupList(_enemyList);

        if (_enemyList.Count == 0)
            return;
        if (_enemyList[0] != null)
        {
            EventBus.InvokeEnemyDetected(this, _enemyList[0].position);
        }
    }
    protected override void OnEnter(GameObject anyObject)
    {
        if (_enemyList.Contains(anyObject.transform) == false)
        {
            _enemyList.Add(anyObject.transform);
        }
    }

    private void DeleteEnemyFromList(Enemy_Stats enemy_Stats)
    {
        if (_enemyList.Contains(enemy_Stats.transform))
        {
            _enemyList.Remove(enemy_Stats.transform);
        }
    }

    protected override void OnExit(GameObject anyObject)
    {
        _enemyList.Remove(anyObject.transform);
    }

}
