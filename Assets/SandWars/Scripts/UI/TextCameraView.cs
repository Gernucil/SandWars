using TMPro;
using UnityEngine;

public class TextCameraView : MonoBehaviour
{
    [SerializeField] private RectTransform _rect;
    [SerializeField] private TextMeshPro _textMeshPro;
    private Camera _camera;
    private void Awake()
    {
        _rect = GetComponent<RectTransform>();
        _textMeshPro = GetComponent<TextMeshPro>();
    }
    private void Start()
    {
        TextTriggerTable.PlayerCameraPosition += CameraCash;
    }
    private void LateUpdate()
    {
        if (_textMeshPro.enabled == true && _camera != null)
        {
            Vector3 directionToCamera = _camera.transform.position - transform.position;
            directionToCamera.y = 0;
            _rect.transform.rotation = Quaternion.LookRotation(-directionToCamera, Vector3.up);
        }
    }
    private void CameraCash(Camera camera)
    {
        _camera = camera;
    }
}
