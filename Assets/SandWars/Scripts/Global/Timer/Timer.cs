using System;
using UnityEngine;

public class Timer
{
    public event Action<float> OnTimerValueChangedEvent;
    public event Action OnTimerFinishedEvent;

    public TimerType _type { get; }
    public float _remainingSecond { get; private set; }
    public bool _isPaused { get; private set; }

    public Timer(TimerType type)
    {
        _type = type;
    }
    public Timer(TimerType type, float seconds) 
    {
        _type = type;
        SetTime(seconds);
    }
    public void SetTime(float seconds)
    {
        _remainingSecond = seconds;
        OnTimerValueChangedEvent?.Invoke(_remainingSecond);
    }
    public void StartWithoutOverrides() 
    {
        if (_remainingSecond == 0)
        {
            Debug.LogError("Timer: You are trying start timer with remaining second equal 0");
            OnTimerFinishedEvent?.Invoke();
        }

        _isPaused = false;
        Subscribe();
        OnTimerValueChangedEvent?.Invoke(_remainingSecond);
    }
    public void StartWithOverrides(float seconds)
    {
        SetTime(seconds);
        StartWithoutOverrides();
    }
    public void Pause()
    {
        _isPaused = true;
        Unsubscribe();
        OnTimerValueChangedEvent?.Invoke(_remainingSecond);
    }

    public void Unpause()
    {
        _isPaused = false;
        Subscribe();
        OnTimerValueChangedEvent?.Invoke(_remainingSecond);
    }
    public void Stop() 
    {        
        Unsubscribe();
        _remainingSecond = 0;

        OnTimerValueChangedEvent?.Invoke(_remainingSecond);
        OnTimerFinishedEvent?.Invoke();
    }
    /*private void OnUpdateTick(float deltaTime)
    {
        if (_isPaused)
        {
            return;
        }
        _remainingSecond -= deltaTime;
        CheckFinish();
    }*/
    private void OnOneSecondTick()
    {
        if (_isPaused)
        {
            return;
        }

        _remainingSecond -= 1f;
        CheckFinish(); 
    }
    private void CheckFinish()
    {
        if (_remainingSecond <= 0)
            Stop();
        else
            OnTimerValueChangedEvent?.Invoke(_remainingSecond);
    }
    private void Subscribe()
    {
        switch (_type)
        {
            case TimerType.UpdateTick:
                //TimeInvoker.Instance.OnUpdateTimeTickedEvent += OnUpdateTick;
                break;
            case TimerType.UpdateTickUnscaled:
                //TimeInvoker.Instance.OnUpdateTimeUnscaledTickedEvent += OnUpdateTick;
                break;
            case TimerType.OneSecTick:
                TimeInvoker.Instance.OnOneSecondTickedEvent += OnOneSecondTick;
                break;
            case TimerType.OneSecTickUnscaled:
                //TimeInvoker.Instance.OnOneSecondUnscaledTickedEvent += OnOneSecondTick;
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }
    private void Unsubscribe()
    {
        switch (_type)
        {
            case TimerType.UpdateTick:
                //TimeInvoker.Instance.OnUpdateTimeTickedEvent -= OnUpdateTick;
                break;
            case TimerType.UpdateTickUnscaled:
                //TimeInvoker.Instance.OnUpdateTimeUnscaledTickedEvent -= OnUpdateTick;
                break;
            case TimerType.OneSecTick:
                TimeInvoker.Instance.OnOneSecondTickedEvent -= OnOneSecondTick;
                break;
            case TimerType.OneSecTickUnscaled:
                //TimeInvoker.Instance.OnOneSecondUnscaledTickedEvent -= OnOneSecondTick;
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }
}
