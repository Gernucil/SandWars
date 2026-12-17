using UnityEngine;
using UnityEngine.UI;

/// <summary>Полоска таймера волны: показывает прогресс из Data_WaveTimer. Своей логики нет — только подписка на события.</summary>
[RequireComponent(typeof(Slider))]
public sealed class UI_ScreenTimer : MonoBehaviour
{
    private Slider _slider;

    private void Awake()
    {
        _slider = GetComponent<Slider>();
    }

    private void OnEnable()
    {
        Data_WaveTimer.TimerValueChanged += OnTimerValueChanged;
        Data_WaveTimer.MaxTimerValue += OnMaxTimerValueChanged;
    }

    private void OnDisable()
    {
        Data_WaveTimer.TimerValueChanged -= OnTimerValueChanged;
        Data_WaveTimer.MaxTimerValue -= OnMaxTimerValueChanged;
    }

    private void OnTimerValueChanged(float elapsed, float maxValue)
    {
        if (_slider == null) return;

        _slider.maxValue = maxValue;
        _slider.value = elapsed;
    }

    private void OnMaxTimerValueChanged(float maxValue)
    {
        if (_slider != null)
            _slider.maxValue = maxValue;
    }
}
