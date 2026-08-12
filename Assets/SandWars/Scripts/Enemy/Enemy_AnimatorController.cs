using UnityEngine;

public class Enemy_AnimatorController : MonoBehaviour
{
    [SerializeField] private Animator _skeletonAnimator;
    void Start()
    {
        _skeletonAnimator = GetComponent<Animator>();
        Enemy.Instance.AgentVelocity += SetVelocityTrigger;
        Enemy_MeleeAttack.OnEnemyAttack += SetAttackTrigger;
        Enemy_Stats.IsDead += IsActiveAnimator;
    }

    private void IsActiveAnimator(bool isActive)
    {
        _skeletonAnimator.enabled = isActive;
    }

    private void SetVelocityTrigger(float velocity)
    {
        _skeletonAnimator.SetFloat("velocity", velocity);
    }

    private void SetAttackTrigger()
    {
        _skeletonAnimator.SetTrigger("isAttacking");
    }
    
}
