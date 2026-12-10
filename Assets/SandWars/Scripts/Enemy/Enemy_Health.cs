using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Здоровье юнита: принимает урон, запускает смерть и раздаёт события.
/// Заменяет старый <c>Enemy_Stats</c>, но больше не наследуется от <see cref="Enemy"/>.
/// </summary>
[DisallowMultipleComponent]
public class Enemy_Health : MonoBehaviour, IDamagable
{
    /// <summary>
    /// Любой юнит в сцене получил урон. Нужно лагерям, которые хотят реагировать
    /// на нападение (например, <see cref="Camp_OverlapCast"/>).
    /// </summary>
    public static event Action<Enemy_Health, int> AnyDamaged;

    /// <summary>Этот юнит получил урон.</summary>
    public event Action<Enemy_Health, int> Damaged;

    /// <summary>Юнит начал умирать (HP &lt;= 0), но ещё не исчез.</summary>
    public event Action<Enemy_Health> DeathStarted;

    /// <summary>Юнит полностью умер и его можно вернуть в пул.</summary>
    public event Action<Enemy_Health> Died;

    [Header("Здоровье")]
    [SerializeField] private int _unitMaxHP = 100;

    [Tooltip("Пауза перед исчезновением, чтобы успели доиграть анимация и партиклы")]
    [SerializeField] private float _deathDelay = 5f;

    [Header("Ссылки (если пусто — находятся автоматически)")]
    [SerializeField] private SkinnedMeshRenderer _aliveSkeletonMeshRenderer;
    [SerializeField] private Collider _boxCollider;

    private Enemy_Navigation _navigation;
    private Coroutine _deathRoutine;
    private WaitForSeconds _deathWait;

    /// <summary>Жив ли юнит.</summary>
    public bool IsAlive { get; private set; }

    /// <summary>Максимальное здоровье из инспектора.</summary>
    public int MaxHP => _unitMaxHP;

    /// <summary>Текущее здоровье.</summary>
    public int CurrentHP { get; private set; }

    private void Awake()
    {
        if (_aliveSkeletonMeshRenderer == null)
            _aliveSkeletonMeshRenderer = GetComponentInChildren<SkinnedMeshRenderer>(true);

        // Берём именно нетриггерный коллайдер: триггер атаки трогать нельзя.
        if (_boxCollider == null)
        {
            foreach (Collider collider in GetComponents<Collider>())
            {
                if (collider.isTrigger) continue;
                _boxCollider = collider;
                break;
            }
        }

        _navigation = GetComponent<Enemy_Navigation>();
        _deathWait = new WaitForSeconds(Mathf.Max(0f, _deathDelay));
    }

    private void OnEnable()
    {
        // Пул переиспользует объект — при выдаче возвращаем здоровье и видимость.
        ResetHealth();
    }

    /// <summary>Возвращает юнита в строй: полное HP, включённые коллайдер и меш.</summary>
    public void ResetHealth()
    {
        if (_deathRoutine != null)
        {
            StopCoroutine(_deathRoutine);
            _deathRoutine = null;
        }

        CurrentHP = _unitMaxHP;
        IsAlive = true;

        if (_boxCollider != null) _boxCollider.enabled = true;
        if (_aliveSkeletonMeshRenderer != null) _aliveSkeletonMeshRenderer.enabled = true;
        if (_navigation != null) _navigation.Resume();
    }

    /// <summary>Наносит урон. После смерти повторный урон игнорируется.</summary>
    public void ApplyDamage(int damage)
    {
        if (!IsAlive || damage <= 0) return;

        CurrentHP -= damage;
        Damaged?.Invoke(this, damage);
        AnyDamaged?.Invoke(this, damage);

        if (CurrentHP <= 0)
            BeginDeath();
    }

    private void BeginDeath()
    {
        IsAlive = false;
        DeathStarted?.Invoke(this);
        _deathRoutine = StartCoroutine(DeathRoutine());
    }

    /// <summary>
    /// Даёт визуалу доиграть, затем прячет меш и коллайдер и сообщает <see cref="Died"/>.
    /// По этому событию спавнер возвращает юнита в пул.
    /// </summary>
    private IEnumerator DeathRoutine()
    {
        yield return _deathWait;

        if (_navigation != null) _navigation.Stop();
        if (_boxCollider != null) _boxCollider.enabled = false;
        if (_aliveSkeletonMeshRenderer != null) _aliveSkeletonMeshRenderer.enabled = false;

        _deathRoutine = null;
        Died?.Invoke(this);
    }
}
