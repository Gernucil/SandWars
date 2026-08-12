using System;
using UnityEngine;
using UnityEngine.UI;

public class CoreStats : MonoBehaviour, IDamagable
{
    [SerializeField] private int _maxHP;
    [SerializeField] private int _currentHP;
    public static event Action<int> CoreHP;
    public static event Action<bool> IsCoreDestroyed;
    public static event Action<int> CoreMaxHP;
    public static event Action<Transform> CoreTransform;
    private void Start()
    {
        CoreHP += CheckHP;
        _currentHP = _maxHP;
        CoreMaxHP?.Invoke(_maxHP);
        CoreTransform?.Invoke(transform);
    }
    public void ApplyDamage(int damage)
    {
        CoreHP?.Invoke(damage);        
    }
    private void CheckHP(int damage)
    {
        _currentHP -= damage;
        if (_currentHP == 0)
        {
            IsCoreDestroyed?.Invoke(true);
        }
    }
    
}
