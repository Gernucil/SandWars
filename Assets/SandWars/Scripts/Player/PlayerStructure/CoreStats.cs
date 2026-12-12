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
        // Ядро уже уничтожено: урон больше не считаем, иначе HP уходит в минус
        // и юниты продолжают бить мёртвый объект.
        if (_currentHP <= 0) return;

        CoreHP?.Invoke(damage);
    }
    private void CheckHP(int damage)
    {
        // Подписчиков на CoreHP может быть несколько за кадр — второй раз HP не трогаем.
        if (_currentHP <= 0) return;

        // Mathf.Max держит HP на нуле: экран смерти срабатывает ровно один раз.
        _currentHP = Mathf.Max(0, _currentHP - damage);
        if (_currentHP == 0)
        {
            IsCoreDestroyed?.Invoke(true);
        }
    }
    
}
