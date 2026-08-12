using UnityEngine;

public class Env_AnimatorComponent : MonoBehaviour
{
    [SerializeField] private static Animator _animator;
    void Start()
    {
        _animator = GetComponent<Animator>();
    }

    public static void SetPlayAnimation(string animName)
    {
        _animator.Play(animName);
    }

    public static void SetBoolAnimation(string animName,bool animBool)
    {
        _animator.SetBool(animName, animBool);
    }
}
