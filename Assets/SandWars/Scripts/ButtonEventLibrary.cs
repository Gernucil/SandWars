using UnityEngine;
using UnityEngine.SceneManagement;

public class ButtonEventLibrary : MonoBehaviour
{
    public void OnDiedScreenClick()
    {
        SceneManager.LoadScene("MainScene");
    }
}
