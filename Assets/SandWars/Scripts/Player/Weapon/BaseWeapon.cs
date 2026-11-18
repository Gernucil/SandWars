using System;
using UnityEngine;

public class BaseWeapon : MonoBehaviour
{
    public static BaseWeapon Instance;
    [SerializeField] private protected Transform _weaponSocket;
    [SerializeField] private protected Transform _startPoint;
    [SerializeField] private int _index;

    private void Awake()
    {
        Instance = this;
    }
    private void Start()
    {
        WeaponPool.instance.Socket = _weaponSocket.transform;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Mouse0))
        {
            if (_index == 0)
            {
                PerformAttack();
            }
                
            if (_index == 1)
                ThrowGrenade();            
        }
        if (Input.GetKeyDown(KeyCode.Alpha1))
             GetWeapon();       
    }
    //здесь мы получаем какое оружие у нас есть в списке и активируем его на сцене
    private void GetWeapon()
    {
        if (_index < 2)
        {
            _index++;
            if (_index >= 2)
                _index = 0;            
        }
        GameObject _staff = WeaponPool.instance.GetPooledObject(_index);
        if (_staff != null) 
        {
            _staff.transform.position = _weaponSocket.position;    
            _staff.SetActive(true);                     
        }
    }
    private protected virtual void PerformAttack() { }
    private protected virtual void ThrowGrenade() { }
}
