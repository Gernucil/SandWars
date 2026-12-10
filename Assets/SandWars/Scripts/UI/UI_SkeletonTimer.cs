using System;

using UnityEngine;
using UnityEngine.UI;

public class UI_SkeletonTimer : MonoBehaviour
{
    private Slider _skeletonTimer;
    private Timer _timer;
    [SerializeField] private float _maxValue;
    [SerializeField] private float _timerSeconds;
    [SerializeField] private TimerType _type;
    
    public static event Action<bool> IsAttackTime;
    public static event Action UpdateWavesCount;
    public static event Action<float> MaxTimerValue;

    [SerializeField] private int _wavesCount;

    private void Awake()
    {
        _skeletonTimer = GetComponent<Slider>();
        _timer = new Timer(_type, _timerSeconds);        
    }
    private void Start()
    {
        // instance может быть ещё не создан, если System.prefab появится позже.
        _maxValue = ComponentManagmentEnemySpawn.instance != null
            ? ComponentManagmentEnemySpawn.instance.SetTime()
            : 1f;
        _skeletonTimer.maxValue = _maxValue;
        _timerSeconds = _maxValue;
        EventBus.OnEnemyDied += OnEnemyKilled;
        MaxTimerValue.Invoke(_maxValue);
        StartTimer();
    }

    private void StartTimer()
    {
        IsAttackTime?.Invoke(false);
        _wavesCount++;
        _timer.OnTimerValueChangedEvent += OnTimerValueChanged;
        _timer.OnTimerFinishedEvent += OnTimerFinished;
        _timer.StartWithOverrides(_skeletonTimer.maxValue);
        if (_wavesCount > 1)
        {
            UpdateWavesCount?.Invoke();
        }
    }

    private void OnTimerValueChanged(float remainingSeconds)
    {
        if (_skeletonTimer.value < _skeletonTimer.maxValue)
        {            
            _skeletonTimer.value += 1;
        }
    }

    private void OnTimerFinished()
    {
        IsAttackTime?.Invoke(true);
        _timer.OnTimerValueChangedEvent -= OnTimerValueChanged;
        _timer.OnTimerFinishedEvent -= OnTimerFinished;
    }
    
    private void OnDisable()
    {
        _timer.OnTimerValueChangedEvent -= OnTimerValueChanged;
        _timer.OnTimerFinishedEvent -= OnTimerFinished;
    }
    private void OnDestroy()
    {
        EventBus.OnEnemyDied -= OnEnemyKilled;
        _timer.OnTimerValueChangedEvent -= OnTimerValueChanged;
        _timer.OnTimerFinishedEvent -= OnTimerFinished;
    }
    void OnEnemyKilled(float costUnit)
    {
        _skeletonTimer.value -= costUnit;
        if (_skeletonTimer.value <= 0)
        {
            StartTimer();
        }
    }
}
