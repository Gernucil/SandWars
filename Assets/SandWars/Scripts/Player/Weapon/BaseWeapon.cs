using UnityEngine;

/// <summary>Базовый класс оружия: точка выстрела и один метод атаки. Ввод, смена оружия и пул — в WeaponController.</summary>
public abstract class BaseWeapon : MonoBehaviour
{
    [Tooltip("Точка, из которой летит выстрел/снаряд. Если пуста — берётся transform оружия.")]
    [SerializeField] private protected Transform _startPoint;

    /// <summary>Мировая точка начала атаки.</summary>
    protected Vector3 Origin => _startPoint != null ? _startPoint.position : transform.position;

    /// <summary>Направление атаки.</summary>
    protected Vector3 Forward => _startPoint != null ? _startPoint.forward : transform.forward;

    /// <summary>Совершает атаку. Вызывается контроллером по ЛКМ.</summary>
    public abstract void Attack();
}
