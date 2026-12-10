using UnityEngine;

/// <summary>
/// Визуальная часть юнита: аниматор и партиклы смерти.
/// Объединяет бывшие <c>Enemy_AnimatorController</c> и <c>Enemy_ParticleController</c>.
/// </summary>
[DisallowMultipleComponent]
public class Enemy_View : MonoBehaviour
{
    [Header("Ссылки (если пусто — находятся автоматически)")]
    [SerializeField] private Animator _animator;
    [SerializeField] private ParticleSystem[] _deathParticles;

    private Enemy _enemy;
    private bool _bound;

    private void Awake()
    {
        _enemy = GetComponent<Enemy>();

        // Аниматор лежит на модели (вложенный FBX), поэтому ищем и в детях.
        if (_animator == null)
            _animator = GetComponentInChildren<Animator>(true);

        if (_deathParticles == null || _deathParticles.Length == 0)
            _deathParticles = GetComponentsInChildren<ParticleSystem>(true);
    }

    private void OnEnable()
    {
        if (_animator != null) _animator.enabled = true;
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

        // Параметр velocity управляет переходами Idle / Walk / Walk_Start.
        _animator.SetFloat("velocity", _enemy.Navigation.Velocity);
    }

    /// <summary>Проигрывает триггер удара в аниматоре.</summary>
    private void PlayAttack()
    {
        if (_animator != null)
            _animator.SetTrigger("isAttacking");
    }

    /// <summary>Запускает партиклы смерти в момент, когда HP упало до нуля.</summary>
    private void PlayDeath(Enemy_Health health)
    {
        if (_deathParticles == null) return;

        foreach (ParticleSystem particle in _deathParticles)
            particle.Play();
    }

    /// <summary>Сбрасывает партиклы при возврате юнита из пула.</summary>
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
