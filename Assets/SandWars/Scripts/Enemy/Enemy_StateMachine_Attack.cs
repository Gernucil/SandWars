using UnityEngine;

/// <summary>
/// Состояние анимации <c>Hit</c>.
/// <para>
/// Наносит урон один раз за вход в состояние, в момент 0.9 нормализованного времени.
/// Это заменяет AnimationEvent: клипы лежат внутри FBX и кодом не редактируются,
/// а состояние уже привязано в контроллере аниматора.
/// </para>
/// </summary>
public class Attack : StateMachineBehaviour
{
    private bool _damageApplied;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        _damageApplied = false;
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        // один удар за вход в состояние, а не каждый кадр, как было раньше
        if (_damageApplied || stateInfo.normalizedTime < 0.9f) return;

        _damageApplied = true;

        // Аниматор живёт на модели-ребёнке, а Enemy_Attack — на корне префаба.
        Enemy_Attack attack = animator.GetComponentInParent<Enemy_Attack>();
        if (attack != null)
            attack.AnimationEvent_Attack();
    }
}
