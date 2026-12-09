using UnityEngine;
/// <summary>
/// Свободное перемещение камеры на сцене
/// </summary>
public class FreeMovementCamera : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    [SerializeField] private float _speed;
    [SerializeField] private float _sensivity;
    
    private Vector3 _velocity;
    private Vector2 _rotation;
    private Vector3 _direction;
    void Start()
    {
        _camera = GetComponent<Camera>();
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        FreeMoveCamera();
        RotationCamera();
    }
    private void FreeMoveCamera()// свободно двигаем камеру в Play Mode и билде
    {
        _direction = new Vector3(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        _velocity = (_direction * _speed) * Time.deltaTime;
        
        Vector3 move = Quaternion.Euler(_camera.transform.eulerAngles.x, _camera.transform.eulerAngles.y, _camera.transform.eulerAngles.z) *
                       new Vector3(_velocity.x, _velocity.z, _velocity.y);
        
        if (_direction != Vector3.zero)
        {
            _camera.transform.position += move;
        }        
    }
    private void RotationCamera()
    {
        Vector2 mouseDelta = new(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        mouseDelta *= _sensivity;
        _rotation.y += mouseDelta.x;
        _rotation.x -= mouseDelta.y;

        _camera.transform.eulerAngles = _rotation;        
    }
}
