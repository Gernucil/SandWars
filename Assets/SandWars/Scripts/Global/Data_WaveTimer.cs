using System;
using UnityEngine;

/// <summary>
/// Логика волн: длина волны, прогресс, штурм базы и счётчик волн. UI и лагеря просто слушают события.
/// </summary>
public sealed class Data_WaveTimer : MonoBehaviour
{
    /// <summary>Волна закончилась: true — лагеря идут на базу, false — началась новая.</summary>
    public static event Action<bool> IsAttackTime;

    /// <summary>Началась следующая волна (для первой не вызывается).</summary>
    public static event Action UpdateWavesCount;

    /// <summary>Длительность волны — по ней считается цена юнита.</summary>
    public static event Action<float> MaxTimerValue;

    /// <summary>Прогресс волны: сколько секунд прошло и сколько длится волна.</summary>
    public static event Action<float, float> TimerValueChanged;

    [Tooltip("Тип тика таймера (обычно OneSecTick)")]
    [SerializeField] private TimerType _type = TimerType.OneSecTick;

    [Tooltip("Длительность волны, если менеджер спавна ещё не появился")]
    [SerializeField, Min(0.1f)] private float _fallbackSeconds = 1f;

    private Timer _timer;
    private float _elapsed;
    private bool _isWaveRunning;
    private int _wavesCount;

    /// <summary>Сколько секунд прошло в текущей волне.</summary>
    public float Elapsed => _elapsed;

    /// <summary>Длительность текущей волны в секундах.</summary>
    public float MaxValue { get; private set; }

    /// <summary>Сколько волн уже началось.</summary>
    public int WavesCount => _wavesCount;

    private void Awake()
    {
        _timer = new Timer(_type, _fallbackSeconds);
    }

    private void Start()
    {
        MaxValue = ComponentManagmentEnemySpawn.instance != null
            ? ComponentManagmentEnemySpawn.instance.SetTime()
            : _fallbackSeconds;

        EventBus.OnEnemyDied += OnEnemyKilled;
        MaxTimerValue?.Invoke(MaxValue);
        StartWave();
    }

    private void OnEnable()
    {
        if (!_isWaveRunning) return;

        SubscribeTimer();
        _timer.Unpause();
    }

    private void OnDisable()
    {
        EventBus.OnEnemyDied -= OnEnemyKilled;
        UnsubscribeTimer();

        // на паузе таймер отписывается от общего тика и не висит в делегате, пока объект выключен
        if (_isWaveRunning)
            _timer.Pause();
    }

    /// <summary>Начинает волну заново: сбрасывает прогресс и запускает отсчёт.</summary>
    public void StartWave()
    {
        _wavesCount++;
        _elapsed = 0f;
        _isWaveRunning = true;

        IsAttackTime?.Invoke(false);
        NotifyValue();

        // перезапуск посреди волны не должен оставлять вторую подписку, иначе прогресс будет прыгать на 2 секунды
        UnsubscribeTimer();
        SubscribeTimer();
        _timer.StartWithOverrides(MaxValue);

        if (_wavesCount > 1)
            UpdateWavesCount?.Invoke();
    }

    private void SubscribeTimer()
    {
        _timer.OnTimerValueChangedEvent -= OnTimerValueChanged;
        _timer.OnTimerFinishedEvent -= OnTimerFinished;
        _timer.OnTimerValueChangedEvent += OnTimerValueChanged;
        _timer.OnTimerFinishedEvent += OnTimerFinished;
    }

    private void UnsubscribeTimer()
    {
        _timer.OnTimerValueChangedEvent -= OnTimerValueChanged;
        _timer.OnTimerFinishedEvent -= OnTimerFinished;
    }

    private void OnTimerValueChanged(float remainingSeconds)
    {
        _elapsed = Mathf.Min(_elapsed + 1f, MaxValue);
        NotifyValue();
    }

    private void OnTimerFinished()
    {
        UnsubscribeTimer();
        _isWaveRunning = false;
        IsAttackTime?.Invoke(true);
    }

    // врага убили: убийства съедают прогресс волны, и она начинается заново
    private void OnEnemyKilled(float cost)
    {
        _elapsed -= cost;
        NotifyValue();

        if (_elapsed <= 0f)
            StartWave();
    }

    private void NotifyValue()
    {
        TimerValueChanged?.Invoke(_elapsed, MaxValue);
    }
}
