using UnityEngine;

/// <summary>Визуал юнита: аниматор и партиклы смерти.</summary>
[DisallowMultipleComponent]
public class Enemy_View : MonoBehaviour
{
    [Header("Ссылки (если пусто — находятся автоматически)")]
    [SerializeField] private Animator _animator;
    [SerializeField] private ParticleSystem[] _deathParticles;

    private Enemy _enemy;
    private bool _bound;

    // последнее отправленное значение — не дёргаем Animator каждый кадр
    private float _lastVelocity = float.NaN;

    private void Awake()
    {
        _enemy = GetComponent<Enemy>();

        // аниматор лежит на модели (вложенный FBX), поэтому ищем и в детях
        if (_animator == null)
            _animator = GetComponentInChildren<Animator>(true);

        if (_deathParticles == null || _deathParticles.Length == 0)
            _deathParticles = GetComponentsInChildren<ParticleSystem>(true);
    }

    private void OnEnable()
    {
        if (_animator != null) _animator.enabled = true;
        _lastVelocity = float.NaN;
        RestartParticles();

        if (_enemy == null || _enemy.Attack == null || _enemy.Health == null) return;

        _enemy.Attack.AttackStarted += PlayAttack;
        _enemy.Health.DeathStarted += PlayDeath;
        _bound = true;
    }

    private void OnDisable()
    {
        if (!_bound || _enemy == null) return;

        if (_enemy.Attack != null) _enemy.Attack.AttackStarted -= PlayAttack;
        if (_enemy.Health != null) _enemy.Health.DeathStarted -= PlayDeath;
        _bound = false;
    }

    private void Update()
    {
        if (_animator == null || _enemy == null || _enemy.Navigation == null) return;

        // velocity управляет переходами Idle / Walk / Walk_Start
        // Animator.SetFloat — вызов в нативный код, поэтому шлём только изменения
        float velocity = _enemy.Navigation.Velocity;
        if (Mathf.Approximately(velocity, _lastVelocity)) return;

        _lastVelocity = velocity;
        _animator.SetFloat("velocity", velocity);
    }

    // триггер удара в аниматоре
    private void PlayAttack()
    {
        if (_animator != null)
            _animator.SetTrigger("isAttacking");
    }

    // партиклы смерти в момент, когда HP упало до нуля
    private void PlayDeath(Enemy_Health health)
    {
        if (_deathParticles == null) return;

        foreach (ParticleSystem particle in _deathParticles)
            particle.Play();
    }

    // сбрасываем партиклы при возврате из пула
    private void RestartParticles()
    {
        if (_deathParticles == null) return;

        foreach (ParticleSystem particle in _deathParticles)
        {
            particle.Stop();
            particle.Clear();
            particle.transform.localPosition = Vector3.zero;
            particle.transform.localRotation = Quaternion.identity;
        }
    }
}
