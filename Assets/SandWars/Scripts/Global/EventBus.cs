using System;
using UnityEngine;

/// <summary>
/// Глобальные события, которые реально нужны разным системам.
/// <para>
/// Раньше здесь лежали ещё <c>GoToPoint</c> и <c>AttackTime</c>, но после
/// перевода врагов на локальные события и <see cref="Camp_PathProvider"/>
/// они стали не нужны и удалены.
/// </para>
/// </summary>
public static class EventBus
{
    /// <summary>Башня нашла цель: передаёт себя и позицию ближайшего врага.</summary>
    public static event Action<Tower_SearchTarget, Vector3> OnEnemyDetected;

    /// <summary>Юнит окончательно исчез. Башни убирают его из своих списков.</summary>
    public static event Action<Transform> EnemyDied;

    /// <summary>Юнит убит во время штурма; передаётся его вклад в таймер волны.</summary>
    public static event Action<float> OnEnemyDied;

    public static void InvokeEnemyDetected(Tower_SearchTarget tower, Vector3 position)
    {
        OnEnemyDetected?.Invoke(tower, position);
    }

    public static void SendEnemyKill(float costUnit)
    {
        OnEnemyDied?.Invoke(costUnit);
    }

    public static void SendEnemyDead(Transform enemy)
    {
        EnemyDied?.Invoke(enemy);
    }
}
