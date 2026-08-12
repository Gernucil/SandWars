using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public static PlayerMovement instance;
    ////////////////////////////////////////
    [Header("Характеристики передвижения персонажа")]
    [SerializeField, Range(0.1f, 2f), Min(0.1f)] private float _rotateSpeed = 1f;
    [SerializeField, Range(10f, 50f), Min(10f)] private float _speedWalk = 15f;
    [SerializeField, Range(20f, 100f), Min(20f)] private float _speedRun = 30f;
    [SerializeField] private float _jumpForce = 1f;
    [SerializeField] private AnimationCurve _jumpCurve;
    [SerializeField] private float _jimpTime;

    ////////////////////////////////////////
    [Header("Компоненты")]
    [SerializeField] private CharacterController _ctrl;
    [SerializeField] private Camera _mainCamera;
    ////////////////////////////////////////
    [Header("Тряска камеры")]
    [SerializeField] private float shakeAmount;
    [SerializeField] private float decreaseFactor;
    [SerializeField] private float _tickDuration;
    ////////////////////////////////////////
    private Vector3 _velocity;    
    private Vector2 _rotation;
    private Vector3 _direction;
    ////////////////////////////////////////
    private readonly float _gravity = -9.81f;
    ////////////////////////////////////////
    public Camera MainCamera { get => _mainCamera; private set => _mainCamera = value; }
    public Vector3 Velocity { get => _velocity; private set => _velocity = value; }

    ////////////////////////////////////////
    void Start()
    {
        Init();
    }

    void Update()
    {
        CtrlCamera();
        CalcVelocity();
    }

    
    private void OnGUI()
    {
        int fps = (int)(1 / Time.unscaledDeltaTime);
        GUI.Label(new Rect(5, 5, 100, 25), fps.ToString("F2") + "FPS");
    }
    
    private void CalcVelocity()
    {
        if (_ctrl.isGrounded && Input.GetKey(KeyCode.Space))
        {
            _velocity.y = 0;
            _velocity.y = Mathf.Sqrt(2f * Mathf.Abs(_gravity) * _jumpForce); ;
        }
        else
        {
            if (Velocity.y >= _gravity && !_ctrl.isGrounded)
            {
                _velocity.y += _gravity * Time.deltaTime;
            }
        }
        _direction = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        _direction *= (Input.GetKey(KeyCode.LeftShift) ? _speedRun : _speedWalk) * Time.deltaTime;
        Vector3 move = Quaternion.Euler(0, MainCamera.transform.eulerAngles.y, 0) * new Vector3(_direction.x, 0, _direction.y);
        
        Velocity = new Vector3(move.x, Velocity.y, move.z);

        _ctrl.Move(Velocity);
    }
    private void CtrlCamera()
    {
        _ctrl.transform.rotation = Quaternion.Euler(_mainCamera.transform.eulerAngles.x, _mainCamera.transform.eulerAngles.y, _mainCamera.transform.eulerAngles.z);
        Vector2 mouseDelta = new(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        mouseDelta *= _rotateSpeed;
        _rotation.y += mouseDelta.x;
        _rotation.x = Mathf.Clamp(_rotation.x - mouseDelta.y, -90, 90);
        _mainCamera.transform.eulerAngles = _rotation;
    }

    private void Dead(bool isDead)
    {
        if (isDead)
        {
            Cursor.lockState = CursorLockMode.Confined;
            enabled = false;
        }
    }

    private void DisableMovement()
    {
        enabled = !enabled;
        if (enabled == false)
        {
            Cursor.lockState = CursorLockMode.Confined;
        }
    }

    private void Init()
    {
        PlayerStats.OnPlayerDied += Dead;
        CoreStats.IsCoreDestroyed += Dead;
        Player_Interaction.IsDisableMovement += DisableMovement;
        _ctrl = GetComponent<CharacterController>();
        _mainCamera = GetComponentInChildren<Camera>();
        Cursor.lockState = CursorLockMode.Locked;
    }
    private void OnDisable()
    {
        PlayerStats.OnPlayerDied -= Dead;
        CoreStats.IsCoreDestroyed -= Dead;
        Player_Interaction.IsDisableMovement -= DisableMovement;
    }
    private void OnDestroy()
    {
        PlayerStats.OnPlayerDied -= Dead;
        CoreStats.IsCoreDestroyed -= Dead;
        Player_Interaction.IsDisableMovement -= DisableMovement;
    }
}