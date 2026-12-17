using UnityEngine;

/// <summary>
/// Передвижение игрока: WASD, прыжок на Space, бег на LeftShift, камера от мыши.
/// Ввод берётся из Player_Input, физика прежняя: CharacterController + гравитация.
/// Пока открыта панель взаимодействия, движение и обзор выключены, курсор свободен.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public sealed class PlayerMovement : MonoBehaviour
{
    ////////////////////////////////////////
    [Header("Характеристики передвижения персонажа")]
    [SerializeField, Range(0.1f, 2f), Min(0.1f)] private float _rotateSpeed = 1f;
    [SerializeField, Range(10f, 50f), Min(10f)] private float _speedWalk = 15f;
    [SerializeField, Range(20f, 100f), Min(20f)] private float _speedRun = 30f;
    [SerializeField] private float _jumpForce = 1f;

    ////////////////////////////////////////
    [Header("Компоненты")]
    [SerializeField] private CharacterController _ctrl;
    [SerializeField] private Camera _mainCamera;

    ////////////////////////////////////////
    private Player_Input _input;
    private Vector3 _velocity;
    private Vector2 _rotation;

    ////////////////////////////////////////
    private readonly float _gravity = -9.81f;

    ////////////////////////////////////////
    private bool _movementEnabled = true;

    ////////////////////////////////////////
    /// <summary>Камера игрока.</summary>
    public Camera MainCamera => _mainCamera;

    /// <summary>Смещение за кадр — отсюда рывок берёт направление.</summary>
    public Vector3 Velocity => _velocity;

    private void Awake()
    {
        _ctrl = GetComponent<CharacterController>();
        _mainCamera = GetComponentInChildren<Camera>();
        _input = GetComponent<Player_Input>();
    }

    private void OnEnable()
    {
        PlayerStats.OnPlayerDied += OnPlayerDied;
        CoreStats.IsCoreDestroyed += OnPlayerDied;
        Player_Interaction.MovementEnabledChanged += SetMovementEnabled;

        Cursor.lockState = CursorLockMode.Locked;
    }

    private void OnDisable()
    {
        PlayerStats.OnPlayerDied -= OnPlayerDied;
        CoreStats.IsCoreDestroyed -= OnPlayerDied;
        Player_Interaction.MovementEnabledChanged -= SetMovementEnabled;
    }

    private void Update()
    {
        if (!_movementEnabled)
            return;

        CtrlCamera();
        CalcVelocity();
    }

    private void CalcVelocity()
    {
        Vector2 moveInput = _input != null ? _input.Move : Vector2.zero;
        bool jumpHeld = _input != null && _input.JumpHeld;
        bool sprintHeld = _input != null && _input.SprintHeld;

        if (_ctrl.isGrounded && jumpHeld)
        {
            _velocity.y = Mathf.Sqrt(2f * Mathf.Abs(_gravity) * _jumpForce);
        }
        else if (_velocity.y >= _gravity && !_ctrl.isGrounded)
        {
            _velocity.y += _gravity * Time.deltaTime;
        }

        Vector2 direction = moveInput * (sprintHeld ? _speedRun : _speedWalk);
        Vector3 move = Quaternion.Euler(0, _mainCamera.transform.eulerAngles.y, 0) * new Vector3(direction.x, 0, direction.y);

        _velocity = new Vector3(move.x, _velocity.y, move.z) * Time.deltaTime;
        _ctrl.Move(_velocity);
    }

    private void CtrlCamera()
    {
        _ctrl.transform.rotation = Quaternion.Euler(
            _mainCamera.transform.eulerAngles.x,
            _mainCamera.transform.eulerAngles.y,
            _mainCamera.transform.eulerAngles.z);

        Vector2 mouseDelta = (_input != null ? _input.Look : Vector2.zero) * _rotateSpeed;
        _rotation.y += mouseDelta.x;
        _rotation.x = Mathf.Clamp(_rotation.x - mouseDelta.y, -90, 90);
        _mainCamera.transform.eulerAngles = _rotation;
    }

    private void OnPlayerDied(bool isDead)
    {
        if (!isDead) return;

        Cursor.lockState = CursorLockMode.Confined;
        enabled = false;
    }

    // включает/выключает движение: курсор отпускаем/блокируем, скорость сбрасываем
    private void SetMovementEnabled(bool isEnabled)
    {
        _movementEnabled = isEnabled;
        Cursor.lockState = isEnabled ? CursorLockMode.Locked : CursorLockMode.Confined;

        if (!isEnabled)
            _velocity = Vector3.zero;
    }
}
