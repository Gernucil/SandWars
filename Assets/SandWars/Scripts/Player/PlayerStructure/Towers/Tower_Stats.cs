using UnityEngine;

public class Tower_Stats : MonoBehaviour
{
    [SerializeField] protected int _towerDamage;
    [SerializeField] protected float _attackRadius;
    [SerializeField] protected float _attackSpeed;
    [SerializeField] protected float _rotationSpeed;

    [Header("Постройка")]
    [Tooltip("Сколько ресурсов стоит постройка этой башни. Цену читает TowerBuildManager.")]
    [SerializeField] private int _buildCost = 50;

    /// <summary>Стоимость постройки башни в ресурсах.</summary>
    public int BuildCost => _buildCost;
}
