using System;
using UnityEngine;

public static class EventBus
{
    public static event Action<Tower_SearchTarget, Vector3> OnEnemyDetected;

    public static event Action<Camp_AttackManagment, Vector3> GoToPoint;

    public static event Action<Enemy_Stats> IsEnemyDead;
    public static event Action<float> OnEnemyDied;
    public static event Action<bool> AttackTime;
    
    public static void InvokeEnemyDetected(Tower_SearchTarget tower, Vector3 pos)
    {
        OnEnemyDetected?.Invoke(tower, pos);
    }
    
    public static void SetPointToGo(Camp_AttackManagment camp, Vector3 point)
    {
        GoToPoint?.Invoke(camp, point);
    }

    public static void SendEnemyKill( float costUnit)
    {
        OnEnemyDied?.Invoke(costUnit);
    }

    public static void SendBehavior(bool IsAttackTime)
    {
        AttackTime?.Invoke(IsAttackTime);
    }

    public static void SendDeadGameObject(Enemy_Stats enemy_Stats)
    {
        IsEnemyDead?.Invoke(enemy_Stats);
    }
}
