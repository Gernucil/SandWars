using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Все инпуты игрока в одном месте (новый Input System). Единственный источник ввода:
/// остальные скрипты читают готовые значения и события, а не Keyboard/Mouse напрямую.
/// </summary>
[DisallowMultipleComponent]
public sealed class Player_Input : MonoBehaviour
{
    // старый InputManager отдавал Mouse X/Y уже умноженными на 0.1 — сохраняем ту же чувствительность
    private const float LookSensitivity = 0.1f;

    /// <summary>WASD: x — A/D, y — W/S.</summary>
    public Vector2 Move { get; private set; }

    /// <summary>Дельта мыши за кадр (уже с чувствительностью InputManager).</summary>
    public Vector2 Look { get; private set; }

    /// <summary>Пробел удерживается.</summary>
    public bool JumpHeld => _jump != null && _jump.IsPressed();

    /// <summary>LeftShift удерживается (бег).</summary>
    public bool SprintHeld => _sprint != null && _sprint.IsPressed();

    /// <summary>ЛКМ нажата в этом кадре (выстрел/бросок).</summary>
    public event Action AttackPressed;

    /// <summary>Цифра 1 — смена оружия.</summary>
    public event Action SwitchWeaponPressed;

    /// <summary>E — взаимодействие.</summary>
    public event Action InteractPressed;

    /// <summary>LeftShift нажат в этом кадре (двойное нажатие — рывок).</summary>
    public event Action SprintPressed;

    /// <summary>Escape нажат в этом кадре — отмена/закрыть панель.</summary>
    public event Action CancelPressed;

    private InputAction _move;
    private InputAction _jump;
    private InputAction _sprint;
    private InputAction _attack;
    private InputAction _switchWeapon;
    private InputAction _interact;
    private InputAction _cancel;

    private void Awake()
    {
        _move = new InputAction("Move", InputActionType.Value);
        _move.AddCompositeBinding("2DVector")
             .With("Up", "<Keyboard>/w")
             .With("Down", "<Keyboard>/s")
             .With("Left", "<Keyboard>/a")
             .With("Right", "<Keyboard>/d");

        _jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");

        _sprint = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
        _sprint.performed += _ => SprintPressed?.Invoke();

        _attack = new InputAction("Attack", InputActionType.Button, "<Mouse>/leftButton");
        _attack.performed += _ => AttackPressed?.Invoke();

        _switchWeapon = new InputAction("SwitchWeapon", InputActionType.Button, "<Keyboard>/1");
        _switchWeapon.performed += _ => SwitchWeaponPressed?.Invoke();

        _interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
        _interact.performed += _ => InteractPressed?.Invoke();

        _cancel = new InputAction("Cancel", InputActionType.Button, "<Keyboard>/escape");
        _cancel.performed += _ => CancelPressed?.Invoke();
    }

    private void Update()
    {
        Move = _move.ReadValue<Vector2>();
        Look = Mouse.current != null ? Mouse.current.delta.ReadValue() * LookSensitivity : Vector2.zero;
    }

    private void OnEnable()
    {
        _move.Enable();
        _jump.Enable();
        _sprint.Enable();
        _attack.Enable();
        _switchWeapon.Enable();
        _interact.Enable();
        _cancel.Enable();
    }

    private void OnDisable()
    {
        _move.Disable();
        _jump.Disable();
        _sprint.Disable();
        _attack.Disable();
        _switchWeapon.Disable();
        _interact.Disable();
        _cancel.Disable();
    }

    private void OnDestroy()
    {
        // InputAction держит нативные ресурсы — освобождаем вместе с объектом
        _move?.Dispose();
        _jump?.Dispose();
        _sprint?.Dispose();
        _attack?.Dispose();
        _switchWeapon?.Dispose();
        _interact?.Dispose();
        _cancel?.Dispose();
    }
}
