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
        // раньше подписка не снималась — событие держало башню после удаления
        EventBus.EnemyDied -= DeleteEnemyFromList;
    }

    private void Update()
    {
        // чистим уничтоженные трансформы и чужие слои. После RemoveAt(i) обязательно continue,
        // иначе ветка слоя обратится к чужому/несуществующему индексу
        for (int i = _enemyList.Count - 1; i >= 0; i--)
        {
            Transform enemy = _enemyList[i];
            if (enemy == null)
            {
                _enemyList.RemoveAt(i);
                continue;
            }

            if ((_targetLayer.value & (1 << enemy.gameObject.layer)) == 0)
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

    // враг окончательно исчез — убираем его из списка цели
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
