using UnityEngine;

public class Shotgun : BaseWeapon
{
    //////////////////////////////////////////////////
    [Header("Ray")]
    [SerializeField, Min(0)] private float _distance = Mathf.Infinity;
    [SerializeField] private int _shotCount = 1;
    [SerializeField] private int _damage = 10;
    [SerializeField] private float _forceValue = 1;
    [SerializeField] private QueryTriggerInteraction _interaction;
    [SerializeField] private LayerMask _layerMask;
    //////////////////////////////////////////////////
    [Header("Particle System")]
    [SerializeField] private ParticleSystem _muzzleEffect;
    [SerializeField] private Sprite _hitEffectPrefab;
    [SerializeField] private float _hitEffectDestroyDelay = 2f;
    //////////////////////////////////////////////////
    [Header("Spread")]
    [SerializeField] private bool _useSpread;
    [SerializeField, Min(0)] private float _spreadFactor = 1f;
    //////////////////////////////////////////////////
    
    //////////////////////////////////////////////////
    [Header("Time between shot")]
    [SerializeField] private float _TimeBetweenShot = 10f; //time between shot - время между выстрелами
    [SerializeField] private float _tick = 0;
    private bool _isShooting = false;
    //////////////////////////////////////////////////
    private Ray ray;//for debuging
    //////////////////////////////////////////////////
    private void Start()
    {
        Init();
    }
    public void Init()
    {
        _weaponSocket = transform.parent;
    }
    private protected override void PerformAttack()
    {        
        if (_isShooting == false)
        {
            for (int i = 0; i <= _shotCount; i++)
                GetRay();
            _isShooting = true;
        } 
    }
    private void Reload(TimeTickSystem.OnTickEventArgs e)
    {
        if (_isShooting)
            if (_tick < _TimeBetweenShot)
            {
                _tick++;
                if (_tick >= _TimeBetweenShot)
                {
                    SoundComponent.PlayReloadSoundEffect();
                    _isShooting = false;                    
                    _tick = 0;
                }
            }        
    }
    private void GetRay()
    {
        Physics.Raycast(ray, out RaycastHit hitInfo, _distance, _layerMask, _interaction);
        var direction = _useSpread ? _startPoint.forward + CalculateSpread() : _startPoint.forward;
        ray = new Ray(origin: _startPoint.position, direction);
        PerformMuzzleEffect();

        if (hitInfo.collider != null)
            if (hitInfo.collider.TryGetComponent(out IDamagable damagable) != false)
                damagable.ApplyDamage(_damage);
        if (hitInfo.rigidbody != null)
            if (hitInfo.rigidbody.TryGetComponent(out Rigidbody rb) != false)
                rb.AddForce(transform.right * _forceValue, ForceMode.Impulse);
        SpawnParticleEffectOnHit(hitInfo);      
    }
    private void OnDisable()
    {
        TimeTickSystem.OnTick -= Reload;
    }
    private void OnEnable()
    {
        TimeTickSystem.OnTick += Reload;
    }
    private Vector3 CalculateSpread()
    {
        return new Vector3
        {
            x = Random.Range(-_spreadFactor, _spreadFactor),
            y = Random.Range(-_spreadFactor, _spreadFactor),
            z = Random.Range(-_spreadFactor, _spreadFactor)
        };
    }
    private void PerformMuzzleEffect()
    {
        if (_muzzleEffect != null)
        {
            _muzzleEffect.Play();
        }
        SoundComponent.PlayFireSoundEffect();
    }
    private void SpawnParticleEffectOnHit(RaycastHit hitInfo)
    {
        if (_hitEffectPrefab != null)
        {
            var hitEffectRotation = Quaternion.LookRotation(hitInfo.normal);
            var hitEffect = Instantiate(_hitEffectPrefab, hitInfo.point, hitEffectRotation);

            Destroy(hitEffect, _hitEffectDestroyDelay);
        }
    }

    private static void DrawRay(Ray ray, Vector3 hitPosition, float distance)
    {
        const float hitPointRadius = .3f;
        Gizmos.DrawRay(ray.origin, ray.direction * distance);
        Gizmos.DrawSphere(hitPosition, hitPointRadius);
    }
    private void OnDrawGizmos()
    {
        var direction = _useSpread ? _startPoint.forward + CalculateSpread() : _startPoint.forward;
        ray = new Ray(origin: _startPoint.position, direction);
        Physics.Raycast(ray, out var hitInfo, _distance, _layerMask, _interaction);
        DrawRay(ray, hitInfo.point, _distance);
    }
}
