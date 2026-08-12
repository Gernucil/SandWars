using UnityEngine;

public class Dash : MonoBehaviour
{
    [Header("Компоненты")]
    public CharacterController characterController;

    [Header("Настройки рывка")]
    [SerializeField] private float dashDistance = 5f;
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private AnimationCurve dashCurve;     // Кривая регулирует скорость рывка во времени

    private bool isDashing = false;
    private float dashTimer = 0f;
    private Vector3 dashStartPosition;
    private Vector3 dashTargetPosition;
    private const float doubleClickTime = .2f;
    [SerializeField, Min(1f)] private float _dashCD = 3;
    private float _clickTime;
    private float _dashCDtimer;
    private PlayerMovement pl;
    void Start()
    {
        pl = GetComponent<PlayerMovement>();
        TimeTickSystem.OnTick += CoolDownDash;
        if (characterController == null)
            characterController = GetComponent<CharacterController>();

        // Создаём кривую по умолчанию, если не назначена вручную
        if (dashCurve == null || dashCurve.keys.Length == 0)
        {
            // Плавный разгон и торможение
            dashCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        }
    }
    void CoolDownDash(TimeTickSystem.OnTickEventArgs e)
    {
        if (_dashCDtimer > 0)
        {
            _dashCDtimer--;
        }
    }
    void Update()
    {
        float lastTimeSinceClick = Time.time - _clickTime;
        if (Input.GetKeyDown(KeyCode.LeftShift))
        {
            if (lastTimeSinceClick <= doubleClickTime)
            {
                if (_dashCDtimer == 0)
                {
                    StartDash();
                    _dashCDtimer = _dashCD;
                }
                    
            }
            _clickTime = Time.time;
        }

        if (isDashing)
        {
            PerformDash();
        }
    }

    void StartDash()
    {
        isDashing = true;
        dashTimer = 0f;
        dashStartPosition = transform.position;

        // Определяем направление, беря его из скрипта игрока
        Vector3 dashDirection = new Vector3(pl.Velocity.x, 0, pl.Velocity.z);
        dashTargetPosition = dashStartPosition + dashDirection * dashDistance;
    }

    void PerformDash()
    {
        dashTimer += Time.deltaTime;
        float t = Mathf.Clamp01(dashTimer / dashDuration); // нормализованное время (0..1)

        // Берем значение кривой для плавного изменения скорости
        float curveValue = dashCurve.Evaluate(t);

        // Вычисляем позицию через интерполяцию и применяем кривую
        Vector3 desiredPosition = Vector3.Lerp(dashStartPosition, dashTargetPosition, curveValue);

        // Перемещаем CharacterController
        Vector3 moveDelta = desiredPosition - transform.position;
        characterController.Move(moveDelta);

        // Завершаем рывок
        if (t >= 1.0f)
        {
            isDashing = false;
            // Финальный довод до точки назначения, чтобы избежать микро-погрешностей
            Vector3 finalDelta = dashTargetPosition - transform.position;
            if (finalDelta.magnitude > 0.01f)
            {
                characterController.Move(finalDelta);
            }
        }
    }
}
