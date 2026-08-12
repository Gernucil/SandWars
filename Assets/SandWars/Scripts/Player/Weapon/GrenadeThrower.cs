using System.Collections;
using UnityEngine;

public class GrenadeThrower : BaseWeapon
{
    [SerializeField] private Transform _throwPoint;
    [SerializeField] private GameObject _prefab;
    [SerializeField] private ForceMode _forceMode;
    [SerializeField] private float _throwForce;
    [SerializeField] private GameObject grenade;
    private protected override void ThrowGrenade()
    {
        grenade = Instantiate(_prefab, _throwPoint.position, _throwPoint.rotation);
        Rigidbody rb = grenade.GetComponent<Rigidbody>();
        rb.AddForce(_throwPoint.forward * _throwForce, _forceMode);
    }    
}
