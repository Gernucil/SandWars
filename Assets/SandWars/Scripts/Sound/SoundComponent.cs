using UnityEngine;

public class SoundComponent : MonoBehaviour
{
    [SerializeField] private AudioSource _fireSound;
    [SerializeField] private AudioSource _reloadSound;
    private static AudioSource _staticFireSound;
    private static AudioSource _staticReloadSound;
    private void Awake()
    {
        _staticFireSound = _fireSound;
        _staticReloadSound = _reloadSound;
    }
    public static void PlayFireSoundEffect()
    {
        _staticFireSound.Play();
    }
    public static void PlayReloadSoundEffect() 
    {
        _staticReloadSound.Play();
    }
}
