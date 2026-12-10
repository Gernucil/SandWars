using UnityEngine;

/// <summary>
/// «Паспорт» юнита. Сам по себе он ничего не делает: только держит ссылки
/// на свои части и позволяет им находить друг друга.
/// <para>
/// Части живут отдельными компонентами на этом же GameObject:
/// <see cref="Enemy_Health"/> — здоровье, <see cref="Enemy_Attack"/> — урон,
/// <see cref="Enemy_Navigation"/> — движение, <see cref="Enemy_View"/> — анимация и партиклы.
/// </para>
/// </summary>
/// <remarks>
/// Раньше здесь было наследование <c>Enemy_Stats : Enemy</c>, из-за которого
/// Unity вызывал только <c>Awake</c> производного класса и ломал базовый.
/// Теперь композиция: никакой скрытой иерархии и никаких перекрытых Awake.
/// </remarks>
[RequireComponent(typeof(Enemy_Health))]
[RequireComponent(typeof(Enemy_Attack))]
[RequireComponent(typeof(Enemy_Navigation))]
public class Enemy : MonoBehaviour
{
    /// <summary>Здоровье и смерть юнита.</summary>
    public Enemy_Health Health { get; private set; }

    /// <summary>Поиск целей в триггере и нанесение урона.</summary>
    public Enemy_Attack Attack { get; private set; }

    /// <summary>Движение по NavMesh.</summary>
    public Enemy_Navigation Navigation { get; private set; }

    /// <summary>Анимация и партиклы. Может отсутствовать, тогда юнит просто без визуала.</summary>
    public Enemy_View View { get; private set; }

    /// <summary>Жив ли юнит прямо сейчас (не «умирает», а именно жив).</summary>
    public bool IsAlive => Health != null && Health.IsAlive;

    private void Awake()
    {
        // Все части лежат на этом же объекте — ищем один раз.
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

    /// <summary>
    /// Передаёт юниту общий маршрут лагеря. Вызывается спавнером при выдаче из пула.
    /// </summary>
    /// <param name="pathProvider">Провайдер пути лагеря, к которому принадлежит юнит.</param>
    public void Initialize(Camp_PathProvider pathProvider)
    {
        if (Navigation != null)
            Navigation.Initialize(pathProvider);
    }

    /// <summary>Сообщает внешним системам (башням), что юнит окончательно исчез.</summary>
    private void HandleDied(Enemy_Health health)
    {
        EventBus.SendEnemyDead(transform);
    }
}
