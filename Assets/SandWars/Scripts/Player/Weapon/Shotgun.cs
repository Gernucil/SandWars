using UnityEngine;

/// <summary>
/// Дробовик: очередь лучей по ЛКМ, перезарядка тиками TimeTickSystem. Ввод сюда не заходит — Attack вызывает WeaponController.
/// </summary>
public sealed class Shotgun : BaseWeapon
{
    [Header("Ray")]
    [SerializeField, Min(0)] private float _distance = Mathf.Infinity;
    [SerializeField] private int _shotCount = 1;
    [SerializeField] private int _damage = 10;
    [SerializeField] private float _forceValue = 1;
    [SerializeField] private QueryTriggerInteraction _interaction;
    [SerializeField] private LayerMask _layerMask;

    [Header("Particle System")]
    [SerializeField] private ParticleSystem _muzzleEffect;
    [SerializeField] private Sprite _hitEffectPrefab;
    [SerializeField] private float _hitEffectDestroyDelay = 2f;
    [SerializeField, Min(1)] private int _hitEffectPoolLimit = 24;

    [Header("Spread")]
    [SerializeField] private bool _useSpread;
    [SerializeField, Min(0)] private float _spreadFactor = 1f;

    [Header("Time between shot")]
    [Tooltip("Сколько тиков TimeTickSystem длится перезарядка")]
    [SerializeField] private float _TimeBetweenShot = 10f;

    private readonly System.Collections.Generic.List<PooledHitEffect> _hitEffects = new();
    private int _hitEffectCursor;
    private int _cooldownTicksLeft;

    private void OnEnable()
    {
        TimeTickSystem.OnTick += OnTick;
    }

    private void OnDisable()
    {
        TimeTickSystem.OnTick -= OnTick;
    }

    public override void Attack()
    {
        if (_cooldownTicksLeft > 0) return;

        PerformMuzzleEffect();

        for (int i = 0; i < _shotCount; i++)
            Shoot();

        _cooldownTicksLeft = Mathf.CeilToInt(_TimeBetweenShot);
    }

    private void OnTick(TimeTickSystem.OnTickEventArgs e)
    {
        if (_cooldownTicksLeft <= 0) return;

        _cooldownTicksLeft--;
        if (_cooldownTicksLeft == 0)
            SoundComponent.PlayReloadSoundEffect();
    }

    private void Shoot()
    {
        Vector3 direction = _useSpread ? Forward + CalculateSpread() : Forward;
        var ray = new Ray(Origin, direction);

        if (Physics.Raycast(ray, out RaycastHit hitInfo, _distance, _layerMask, _interaction))
        {
            if (hitInfo.collider.TryGetComponent(out IDamagable damagable))
                damagable.ApplyDamage(_damage);

            if (hitInfo.rigidbody != null)
                hitInfo.rigidbody.AddForce(direction * _forceValue, ForceMode.Impulse);

            SpawnHitEffect(hitInfo);
        }
    }

    private void PerformMuzzleEffect()
    {
        if (_muzzleEffect != null)
            _muzzleEffect.Play();

        SoundComponent.PlayFireSoundEffect();
    }

    private Vector3 CalculateSpread()
    {
        return new Vector3(
            Random.Range(-_spreadFactor, _spreadFactor),
            Random.Range(-_spreadFactor, _spreadFactor),
            Random.Range(-_spreadFactor, _spreadFactor));
    }

    private void SpawnHitEffect(RaycastHit hitInfo)
    {
        if (_hitEffectPrefab == null) return;

        PooledHitEffect hitEffect = GetHitEffect();
        if (hitEffect == null) return;

        hitEffect.transform.SetPositionAndRotation(hitInfo.point, Quaternion.LookRotation(hitInfo.normal));
        hitEffect.Show(_hitEffectDestroyDelay);
    }

    // берём свободный эффект из пула, создаём новый или переиспользуем старый
    private PooledHitEffect GetHitEffect()
    {
        for (int i = 0; i < _hitEffects.Count; i++)
        {
            PooledHitEffect pooled = _hitEffects[i];
            if (pooled != null && !pooled.gameObject.activeSelf)
                return pooled;
        }

        if (_hitEffects.Count < _hitEffectPoolLimit)
        {
            // _hitEffectPrefab — это Sprite, а не префаб: Instantiate(Sprite) клонирует ассет и ничего не рисует,
            // поэтому собираем объект вручную
            var instance = new GameObject("HitEffect");
            var spriteRenderer = instance.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = _hitEffectPrefab;
            instance.SetActive(false);

            PooledHitEffect created = instance.AddComponent<PooledHitEffect>();
            _hitEffects.Add(created);
            return created;
        }

        // пул упёрся в лимит — берём самый старый эффект
        if (_hitEffects.Count == 0) return null;

        PooledHitEffect oldest = _hitEffects[_hitEffectCursor];
        _hitEffectCursor = (_hitEffectCursor + 1) % _hitEffects.Count;
        return oldest;
    }
}
