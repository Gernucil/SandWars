using UnityEngine;
/// <summary>
/// Класс для переключения между скриптами на камере
/// </summary>
public class ScriptsList : MonoBehaviour
{
    private FreeMovementCamera FreeMove;
    void Start()
    {
        FreeMove = GetComponent<FreeMovementCamera>();
    }

    void Update()
    {
        
    }
}
