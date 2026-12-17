using UnityEngine;

/// <summary>Рывок по двойному нажатию LeftShift.</summary>
[RequireComponent(typeof(CharacterController))]
public sealed class Dash : MonoBehaviour
{
    [Header("Настройки рывка")]
    [SerializeField] private float dashDistance = 5f;
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private AnimationCurve dashCurve; // Кривая регулирует скорость рывка во времени
    [SerializeField, Min(1f)] private float _dashCD = 3;

    // Промежуток между нажатиями, который считается двойным кликом
    private const float DoubleClickTime = 0.2f;

    private CharacterController _ctrl;
    private PlayerMovement _movement;
    private Player_Input _input;

    private bool _isDashing;
    private float _dashTimer;
    private Vector3 _dashStart;
    private Vector3 _dashTarget;

    private float _lastPressTime;
    private float _cooldownLeft;

    private void Awake()
    {
        _ctrl = GetComponent<CharacterController>();
        _movement = GetComponent<PlayerMovement>();
        _input = GetComponent<Player_Input>();

        // Создаём кривую по умолчанию, если не назначена вручную — плавный разгон и торможение
        if (dashCurve == null || dashCurve.keys.Length == 0)
            dashCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    }

    private void OnEnable()
    {
        TimeTickSystem.OnTick += CoolDownDash;

        if (_input != null)
            _input.SprintPressed += OnSprintPressed;
    }

    private void OnDisable()
    {
        TimeTickSystem.OnTick -= CoolDownDash;

        if (_input != null)
            _input.SprintPressed -= OnSprintPressed;
    }

    private void Update()
    {
        if (_isDashing)
            PerformDash();
    }

    private void OnSprintPressed()
    {
        bool isDoublePress = Time.time - _lastPressTime <= DoubleClickTime;
        _lastPressTime = Time.time;

        if (!isDoublePress || _cooldownLeft > 0f) return;

        StartDash();
        _cooldownLeft = _dashCD;
    }

    private void CoolDownDash(TimeTickSystem.OnTickEventArgs e)
    {
        if (_cooldownLeft > 0f)
            _cooldownLeft--;
    }

    private void StartDash()
    {
        _isDashing = true;
        _dashTimer = 0f;
        _dashStart = transform.position;

        // Определяем направление, беря его из скрипта игрока
        Vector3 direction = _movement != null ? new Vector3(_movement.Velocity.x, 0f, _movement.Velocity.z) : Vector3.zero;
        _dashTarget = _dashStart + direction * dashDistance;
    }

    private void PerformDash()
    {
        _dashTimer += Time.deltaTime;
        float t = Mathf.Clamp01(_dashTimer / dashDuration); // нормализованное время (0..1)

        // Берем значение кривой для плавного изменения скорости
        // Вычисляем позицию через интерполяцию и применяем кривую
        Vector3 desired = Vector3.Lerp(_dashStart, _dashTarget, dashCurve.Evaluate(t));
        // Перемещаем CharacterController
        _ctrl.Move(desired - transform.position);

        if (t < 1f) return;

        // Завершаем рывок
        // Финальный довод до точки назначения, чтобы избежать микро-погрешностей
        Vector3 remainder = _dashTarget - transform.position;
        if (remainder.sqrMagnitude > 0.0001f)
            _ctrl.Move(remainder);

        _isDashing = false;
    }
}
