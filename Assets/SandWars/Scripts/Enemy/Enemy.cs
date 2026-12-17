using UnityEngine;

/// <summary>
/// Паспорт юнита: держит ссылки на свои части, чтобы они могли найти друг друга.
/// Сам по себе ничего не делает.
/// </summary>
[RequireComponent(typeof(Enemy_Health))]
[RequireComponent(typeof(Enemy_Attack))]
[RequireComponent(typeof(Enemy_Navigation))]
public class Enemy : MonoBehaviour
{
    /// <summary>Здоровье и смерть.</summary>
    public Enemy_Health Health { get; private set; }

    /// <summary>Атака по целям в триггере.</summary>
    public Enemy_Attack Attack { get; private set; }

    /// <summary>Движение по NavMesh.</summary>
    public Enemy_Navigation Navigation { get; private set; }

    /// <summary>Анимация и партиклы. Может не быть — тогда юнит без визуала.</summary>
    public Enemy_View View { get; private set; }

    /// <summary>Жив ли юнит.</summary>
    public bool IsAlive => Health != null && Health.IsAlive;

    private void Awake()
    {
        // все части на этом же объекте — ищем один раз
        Health = GetComponent<Enemy_Health>();
        Attack = GetComponent<Enemy_Attack>();
        Navigation = GetComponent<Enemy_Navigation>();
        View = GetComponent<Enemy_View>();
    }

    private void OnEnable()
    {
        if (Health != null)
            Health.Died += HandleDied;
    }

    private void OnDisable()
    {
        if (Health != null)
            Health.Died -= HandleDied;
    }

    /// <summary>Отдаёт юниту общий маршрут лагеря. Вызывается спавнером при выдаче из пула.</summary>
    /// <param name="pathProvider">Провайдер пути лагеря.</param>
    public void Initialize(Camp_PathProvider pathProvider)
    {
        if (Navigation != null)
            Navigation.Initialize(pathProvider);
    }

    // юнит окончательно исчез — сообщаем башням
    private void HandleDied(Enemy_Health health)
    {
        EventBus.SendEnemyDead(transform);
    }
}
