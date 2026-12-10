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
        EventBus.EnemyDied += DeleteEnemyFromList;
    }

    private void OnDestroy()
    {
        // Раньше подписка не снималась — статическое событие держало башню после удаления.
        EventBus.EnemyDied -= DeleteEnemyFromList;
    }

    private void Update()
    {
        // Чистим только реально уничтоженные трансформы.
        for (int i = _enemyList.Count - 1; i >= 0; i--)
        {
            if (_enemyList[i] == null)
                _enemyList.RemoveAt(i);
        }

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

    /// <summary>Враг окончательно исчез — убираем его трансформ из списка цели.</summary>
    private void DeleteEnemyFromList(Transform enemy)
    {
        if (_enemyList == null) return;

        _enemyList.Remove(enemy);
    }

    protected override void OnExit(GameObject anyObject)
    {
        _enemyList.Remove(anyObject.transform);
    }

}
