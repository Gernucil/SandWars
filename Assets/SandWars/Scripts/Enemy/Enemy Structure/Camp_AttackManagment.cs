using System;
using System.Collections;
using UnityEngine;

public class Camp_AttackManagment : MonoBehaviour
{
    public static Camp_AttackManagment instance;
    [SerializeField] private Transform _playerBase;
    [SerializeField] private Transform _collectionPoint;
    public bool bib;

    private WaitForSeconds _delay = new(1);
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        _collectionPoint = transform.Find("EnemyCollectionPoint");
    }
    private void OnEnable()
    {
        SubscribeEvent();
    }
    
    private void AttackBase(bool check)
    {
        bib = check;
        Vector3 position;
        if (bib)
            position = _playerBase.position;
        else position = _collectionPoint.position;
        
        EventBus.SetPointToGo(this, position);
    }

    private void GetPlayerBasePosition(Transform playerBasePosition)
    {
        _playerBase = playerBasePosition;
    }
    private void OnDisable()
    {
        UnsubscribeEvent();
    }
    private void OnDestroy()
    {
        UnsubscribeEvent();
    }
    private void SubscribeEvent()
    {
        UI_SkeletonTimer.IsAttackTime += AttackBase;
        CoreStats.CoreTransform += GetPlayerBasePosition;
    }
    private void UnsubscribeEvent()
    {
        UI_SkeletonTimer.IsAttackTime -= AttackBase;
        CoreStats.CoreTransform -= GetPlayerBasePosition;
    }
}
