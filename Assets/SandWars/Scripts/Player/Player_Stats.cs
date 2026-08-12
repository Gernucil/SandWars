using System;
using UnityEngine;
using UnityEngine.UI;

public class PlayerStats : MonoBehaviour, IDamagable
{
    [SerializeField] private int _currentHP;
    [SerializeField] private int _maxHP = 100;
    public static event Action<bool> OnPlayerDied;
    public static event Action<int> PlayerHP;
    public static event Action<int> PlayerMaxHP;
    private void Start()
    {
        PlayerHP += CheckHP;
        _currentHP = _maxHP;
        PlayerMaxHP?.Invoke(_maxHP);
    }
    public void ApplyDamage(int damage)
    {
        PlayerHP?.Invoke(damage);
    }
    private void CheckHP(int damage)
    {
        if (_currentHP > 0)
            _currentHP -= damage;
        else if (_currentHP <= 0)
        {
            OnPlayerDied?.Invoke(true);
            gameObject.layer = 13; // 13 - DeadLayer
        }
    }
}
