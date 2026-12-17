using System.Collections.Generic;
using UnityEngine;

/// <summary>Гранатомёт: бросает гранаты из пула по атаке. Гранаты не создаются заново — прячутся и используются снова.</summary>
public sealed class GrenadeThrower : BaseWeapon
{
    [SerializeField] private GameObject _prefab;
    [SerializeField] private ForceMode _forceMode = ForceMode.Impulse;
    [SerializeField] private float _throwForce = 100f;
    [Tooltip("Сколько гранат держим в пуле одновременно")]
    [SerializeField] private int _poolLimit = 8;

    private readonly List<Grenade> _pool = new();

    public override void Attack()
    {
        Grenade grenade = TakeGrenade();
        if (grenade == null) return;

        Quaternion rotation = _startPoint != null ? _startPoint.rotation : transform.rotation;
        grenade.transform.SetPositionAndRotation(Origin, rotation);
        grenade.gameObject.SetActive(true);

        Rigidbody body = grenade.GetComponent<Rigidbody>();
        if (body == null) return;

        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.AddForce(Forward * _throwForce, _forceMode);
    }

    // берём свободную гранату из пула или создаём новую, пока не упёрлись в лимит
    private Grenade TakeGrenade()
    {
        for (int i = 0; i < _pool.Count; i++)
        {
            Grenade pooled = _pool[i];
            if (pooled != null && !pooled.gameObject.activeSelf)
                return pooled;
        }

        if (_pool.Count >= _poolLimit) return null;

        GameObject instance = Instantiate(_prefab);
        Grenade created = instance.GetComponent<Grenade>();
        if (created == null)
        {
            Debug.LogWarning("[GrenadeThrower] У префаба гранаты нет компонента Grenade.", this);
            Destroy(instance);
            return null;
        }

        created.MarkPooled();
        instance.SetActive(false);
        _pool.Add(created);
        return created;
    }
}
