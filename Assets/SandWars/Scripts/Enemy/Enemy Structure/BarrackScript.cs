using System;
using UnityEngine;

public class BarrackScript : MonoBehaviour, IDamagable
{
    [SerializeField] private int _structureHP;
    [SerializeField] private int _structureMaxHP;

    public static event Action<GameObject> ObjectiveDestroyed;
    private void Start()
    {
        _structureHP = _structureMaxHP;
    }
    public void ApplyDamage(int damage)
    {
        _structureHP -= damage;
        if (_structureHP <= 0)
        {
            gameObject.SetActive(false); 
        }
    }
    private void OnDisable()
    {
        ObjectiveDestroyed?.Invoke(gameObject);
    }
    /*private void OnEnable()
    {
        CampEnemySpawn.Instance.AddObjectToList(gameObject);
    }*/
}
