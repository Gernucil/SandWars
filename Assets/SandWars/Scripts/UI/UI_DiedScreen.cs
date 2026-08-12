using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class UI_DiedScreen : MonoBehaviour, IReloadScene
{
    [SerializeField] private TextMeshProUGUI _textMeshPro;
    [SerializeField] private AudioSource _diedSound;
    [SerializeField] private Animation _diedScreen;
    private void Start()
    {
        _textMeshPro = GetComponentInChildren<TextMeshProUGUI>();
        _diedScreen = GetComponent<Animation>();
        _diedSound = GetComponent<AudioSource>();
        PlayerStats.OnPlayerDied += PlayerDied;
        CoreStats.IsCoreDestroyed += CoreDestroyed;
    }
    private void PlayerDied(bool isPlayerDead)
    {
        _textMeshPro.text = "Смерть настигла тебя";
        _diedSound.Play();
        _diedScreen.Play();
    }
    private void CoreDestroyed(bool isCoreDestroyed)
    {
        _textMeshPro.text = "ВАШЕ ЯДРО УНИЧТОЖЕНО";
        _diedSound.Play();
        _diedScreen.Play();
    }
    
    public void ReloadScene()
    {
        SceneManager.LoadScene("MainScene");
    }
}
