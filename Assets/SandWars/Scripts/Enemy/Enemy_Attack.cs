using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Атака юнита: копит кулдаун, просит проиграть анимацию удара и наносит урон
/// по целям, которые находятся в триггере (сфера на корне префаба).
/// </summary>
/// <remarks>
/// Урон наносится НЕ по таймеру, а из анимации: состояние <c>Hit</c> вызывает
/// <see cref="AnimationEvent_Attack"/> один раз за удар (см. <c>Enemy_StateMachine_Attack.cs</c>).
/// Таймер здесь только запускает сам удар, иначе урон не был бы привязан к анимации.
/// </remarks>
[DisallowMultipleComponent]
public class Enemy_Attack : MonoBehaviour
{
    [Header("Цели, попавшие в триггер атаки")]
    [SerializeField] private List<Collider> _listCollider = new();

    [Header("Урон")]
    [SerializeField] private int _damage = 5;

    [Tooltip("Секунд между ударами. Урон приходит из анимации, это только ритм")]
    [SerializeField] private float _attackSpeed = 1.5f;

    [Header("Проверка препятствий")]
    [SerializeField] private bool _considerObstacles;
    [SerializeField] private LayerMask _obstacleLayerMask;
    [SerializeField] private LayerMask _searchLayerMask;

    /// <summary>
    /// Пора проиграть анимацию удара. Если подписчиков нет (нет аниматора),
    /// урон наносится сразу, чтобы юнит не остался безобидным.
    /// </summary>
    public event Action AttackStarted;

    private Enemy_Health _health;
    private float _timer;

    private void Awake()
    {
        _health = GetComponent<Enemy_Health>();
    }

    private void OnEnable()
    {
        // Пул переиспользует объект: старые цели могли остаться от прошлой жизни.
        _listCollider.Clear();
        _timer = _attackSpeed; // первый удар — сразу после появления
    }

    private void Update()
    {
        // Мёртвый юнит не бьёт, даже пока проигрывается пауза перед исчезновением.
        if (_health != null && !_health.IsAlive) return;

        if (_listCollider.Count == 0)
        {
            _timer = _attackSpeed;
            return;
        }

        _timer += Time.deltaTime;
        if (_timer < _attackSpeed) return;

        _timer = 0f;

        if (AttackStarted != null)
            AttackStarted.Invoke();   // дальше урон придёт из анимации
        else
            AnimationEvent_Attack();  // аниматора нет — бьём сразу
    }

    private void OnTriggerEnter(Collider other)
    {
        if ((_searchLayerMask.value & (1 << other.gameObject.layer)) == 0) return;
        if (_listCollider.Contains(other)) return;

        _listCollider.Add(other);
    }

    private void OnTriggerExit(Collider other)
    {
        if ((_searchLayerMask.value & (1 << other.gameObject.layer)) == 0) return;

        _listCollider.Remove(other);
    }

    /// <summary>
    /// Точка нанесения урона. Вызывается из состояния анимации <c>Hit</c>
    /// (или напрямую, если аниматора нет).
    /// </summary>
    public void AnimationEvent_Attack()
    {
        for (int i = _listCollider.Count - 1; i >= 0; i--)
        {
            Collider target = _listCollider[i];

            // Цель могли убить/удалить между кадрами — чистим список на месте.
            if (target == null)
            {
                _listCollider.RemoveAt(i);
                continue;
            }

            if (!target.TryGetComponent(out IDamagable damage)) continue;

            if (_considerObstacles)
            {
                bool hasObstacle = Physics.Linecast(
                    transform.position,
                    target.transform.position,
                    _obstacleLayerMask.value);

                if (hasObstacle) continue;
            }

            damage.ApplyDamage(_damage);
        }
    }

    /// <summary>
    /// Совместимость с клипом удара: в FBX лежит AnimationEvent с именем
    /// <c>TryAttackListMember</c> (так назывался метод до рефакторинга).
    /// Имена событий внутри FBX кодом не правятся, поэтому метод оставлен как вход.
    /// </summary>
    public void TryAttackListMember() => AnimationEvent_Attack();
}
