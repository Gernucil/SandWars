using System;
using UnityEngine;

public class CheckPoint : MonoBehaviour
{
    [SerializeField] private Transform _nextPoint;
    public static event Action<Vector3> NextPoint;
    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out Enemy enemy) == true)
        {
            NextPoint?.Invoke(_nextPoint.position);
        }                
    }
}
