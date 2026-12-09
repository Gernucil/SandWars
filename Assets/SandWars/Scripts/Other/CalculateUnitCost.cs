using Unity.VisualScripting;
using UnityEngine;

public class CalculateUnitCost: MonoBehaviour
{        
    public float _unitCost = 0;
    [SerializeField] private float _maxTimerValue = 0;
    [SerializeField] private float _unitsCount = 0;
    private void Update()
    {
        if (_unitsCount != 0 && _maxTimerValue != 0)
        {
            CalculateCost();
        }
    }
    private void OnEnable()
    {
        Camp_EnemySpawn.UnitsCount += GetUnitsCount;
        UI_SkeletonTimer.MaxTimerValue += GetMaxTimerValue;
    }
    private void CalculateCost()
    {
        _unitCost = _maxTimerValue / _unitsCount;
    }
    public float GetUnitCost()
    {
        return _unitCost;
    }
    private void GetUnitsCount(int unitCount)
    {
        _unitsCount += unitCount;
    }
    private void GetMaxTimerValue(float maxTimerValue) 
    {
        _maxTimerValue = maxTimerValue;
    }
    private void OnDisable()
    {
        Camp_EnemySpawn.UnitsCount -= GetUnitsCount;
        UI_SkeletonTimer.MaxTimerValue -= GetMaxTimerValue;
    }
}
