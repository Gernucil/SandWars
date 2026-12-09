using UnityEngine;

public class FPS_Counter : MonoBehaviour
{
    private Rect rect = new(5, 5, 100, 25);

    private void OnGUI()
    {
        int fps = (int)(1 / Time.unscaledDeltaTime);
        GUI.Label(rect, fps.ToString("F2") + "FPS");
    }
}
