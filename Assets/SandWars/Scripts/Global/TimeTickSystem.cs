using System;
using UnityEngine;

public class TimeTickSystem : MonoBehaviour
{
    public class OnTickEventArgs : EventArgs {  public int tick; }
    public static event Action<OnTickEventArgs> OnTick;
    private const float TICK_TIMER_MAX = .2f;
    [SerializeField] private int tick;
    private float tickTimer;

    private void Awake()
    {
        tick = 0;
    }
    private void Update()
    {
        tickTimer += Time.deltaTime;
        if (tickTimer >= TICK_TIMER_MAX)
        {
            tickTimer -= TICK_TIMER_MAX;
            tick++;
            OnTick?.Invoke(new OnTickEventArgs { tick = tick });
        }
    }
}
