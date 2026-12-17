using UnityEngine;
using UnityEngine.UI;

public class UI_SlidersHP : MonoBehaviour
{
    [SerializeField] private Slider _sliderPlayerHP;
    [SerializeField] private Slider _sliderCoreHP;
    private void Awake()
    {
        PlayerStats.PlayerHP += GetPlayerDamageToUI;
        PlayerStats.PlayerMaxHP += SetPlayerSliderMaxValue;
        CoreStats.CoreHP += GetCoreDamageToUI;
        CoreStats.CoreMaxHP += SetCoreSliderMaxValue;
    }

    private void OnDestroy()
    {
        // статические события живут дольше сцены — отписываемся, чтобы не держать уничтоженные слайдеры
        PlayerStats.PlayerHP -= GetPlayerDamageToUI;
        PlayerStats.PlayerMaxHP -= SetPlayerSliderMaxValue;
        CoreStats.CoreHP -= GetCoreDamageToUI;
        CoreStats.CoreMaxHP -= SetCoreSliderMaxValue;
    }
    private void SetPlayerSliderMaxValue(int maxPlayerHP)
    {
        _sliderPlayerHP.maxValue = maxPlayerHP;
        _sliderPlayerHP.value = maxPlayerHP;
    }
    private void SetCoreSliderMaxValue(int maxCoreHP)
    {
        _sliderCoreHP.maxValue = maxCoreHP;
        _sliderCoreHP.value = maxCoreHP;
    }
    private void GetPlayerDamageToUI(int damage)
    {
        _sliderPlayerHP.value -= damage;
    }
    private void GetCoreDamageToUI(int damage)
    {
        _sliderCoreHP.value -= damage;
    }

}
