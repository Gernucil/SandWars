using UnityEngine;

public class TestDamageTrigger : MonoBehaviour
{
    private int _damage = 100;
    private void OnTriggerEnter(Collider other)
    {
        other.TryGetComponent(out IDamagable damage);
        if (damage != null)
        {
            damage.ApplyDamage(_damage);
        }
    }
}
