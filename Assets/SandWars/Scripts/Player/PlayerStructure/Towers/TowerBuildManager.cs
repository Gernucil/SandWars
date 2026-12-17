using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Постройка башен по клику в точку мира. Кнопка магазина вызывает SelectTower, под курсором
/// показываем призрак, ЛКМ ставит башню, ПКМ или Escape отменяют. Клики по UI игнорируются.
/// </summary>
[DisallowMultipleComponent]
public sealed class TowerBuildManager : MonoBehaviour
{
    [Header("Луч из камеры")]
    [Tooltip("Камера, из которой пускается луч. Если не задана — берётся Camera.main.")]
    [SerializeField] private Camera _camera;

    [Tooltip("Слои пола: во что должен попасть луч, чтобы появилась точка постройки.")]
    [SerializeField] private LayerMask _groundMask = ~0;

    [Tooltip("Максимальная дистанция луча от камеры до пола.")]
    [SerializeField] private float _maxRayDistance = 500f;

    [Header("Ограничение по высоте")]
    [Tooltip("Ставить башню строго на уровень пола, игнорируя высоту точки клика.")]
    [SerializeField] private bool _snapToFloor;

    [Tooltip("Уровень пола по Y: ниже этой высоты башня не опускается.")]
    [SerializeField] private float _floorLevel;

    [Header("Проверка места")]
    [Tooltip("Слои уже построенных башен. Пусто — проверка выключена.")]
    [SerializeField] private LayerMask _occupiedMask;

    [Tooltip("Размер области, в которой не должно быть других башен.")]
    [SerializeField] private Vector3 _occupiedCheckSize = new(2f, 2f, 2f);

    [Header("Постройка")]
    [Tooltip("Необязательный контейнер для башен. Если не задан — башня создаётся в корне сцены.")]
    [SerializeField] private Transform _towerParent;

    [Tooltip("Оставлять башню выбранной после постройки, чтобы ставить несколько подряд.")]
    [SerializeField] private bool _keepSelectionAfterBuild;

    /// <summary>Менеджер постройки в сцене (один).</summary>
    public static TowerBuildManager Instance { get; private set; }

    /// <summary>Выбранный префаб башни или null.</summary>
    public GameObject SelectedTowerPrefab { get; private set; }

    /// <summary>Цена выбранной башни.</summary>
    public int SelectedCost => _selectedCost;

    /// <summary>Есть ли выбранная башня.</summary>
    public bool HasSelection => SelectedTowerPrefab != null;

    /// <summary>Выбор башни изменился: передаём префаб или null.</summary>
    public event Action<GameObject> SelectionChanged;

    /// <summary>Закрыть окно магазина после выбора башни.</summary>
    public event Action CloseWindow;

    private InputAction _buildAction;
    private InputAction _cancelAction;
    private int _selectedCost;
    [SerializeField] private bool _buildRequested;

    private GameObject _preview;
    private MonoBehaviour[] _previewBehaviours;
    private Collider[] _previewColliders;

    private void Awake()
    {
        // второй экземпляр не нужен — он будет перехватывать клики
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }

        Instance = this;

        _buildAction = new InputAction("TowerBuild", InputActionType.Button, "<Mouse>/leftButton");
        _buildAction.performed += OnBuildPressed;

        _cancelAction = new InputAction("TowerCancel", InputActionType.Button);
        _cancelAction.AddBinding("<Mouse>/rightButton");
        _cancelAction.AddBinding("<Keyboard>/escape");
        _cancelAction.performed += OnCancelPressed;
    }

    private void OnEnable()
    {
        if (HasSelection)
            SetActionsEnabled(true);
    }

    private void OnDisable()
    {
        _buildRequested = false;
        SetActionsEnabled(false);
        SetPreviewVisible(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        DestroyPreview();
        DisposeActions();
    }

    private void Update()
    {
        if (!HasSelection || _preview == null)
            return;

        if (!TryGetGroundPoint(out Vector3 groundPoint))
        {
            SetPreviewVisible(false);
            return;
        }

        SetPreviewVisible(true);
        _preview.transform.SetPositionAndRotation(ClampToFloor(groundPoint), SelectedTowerPrefab.transform.rotation);
    }

    private void LateUpdate()
    {
        if (!_buildRequested)
            return;
        if (_buildRequested)
            TryBuild();
    }

    /// <summary>Выбирает башню для постройки. Цена берётся из Tower_Stats на префабе.</summary>
    /// <param name="towerPrefab">Префаб башни.</param>
    public void SelectTower(GameObject towerPrefab)
    {
        if (towerPrefab == null)
            return;

        Tower_Stats stats = towerPrefab.GetComponentInChildren<Tower_Stats>(true);
        if (stats == null)
        {
            Debug.LogWarning($"[TowerBuildManager] У префаба '{towerPrefab.name}' нет Tower_Stats — цену взять неоткуда.", this);
            return;
        }

        SelectedTowerPrefab = towerPrefab;
        _selectedCost = stats.BuildCost;
        CreatePreview();
        SetActionsEnabled(true);
        SelectionChanged?.Invoke(SelectedTowerPrefab);
        CloseWindow?.Invoke();
    }

    /// <summary>Отменяет выбор башни.</summary>
    public void CancelSelection()
    {
        if (!HasSelection)
            return;

        SelectedTowerPrefab = null;
        _selectedCost = 0;
        DestroyPreview();
        SetActionsEnabled(false);
        SelectionChanged?.Invoke(null);
    }

    private void OnBuildPressed(InputAction.CallbackContext context)
    {
        if (!HasSelection)
            return;
        if (context.performed)
            _buildRequested = true;        
    }

    private void TryBuild()
    {
        _buildRequested = false;
        if (!HasSelection)
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (!TryGetGroundPoint(out Vector3 groundPoint))
            return;

        Vector3 position = ClampToFloor(groundPoint);
        if (IsOccupied(position))
            return;

        Store store = Store.Instance;
        if (store == null)
        {
            Debug.LogWarning("[TowerBuildManager] На сцене нет Store — ресурсы не с кого списывать.", this);
            return;
        }

        if (!store.TrySpend(_selectedCost))
            return;

        GameObject tower = PromotePreview(position);
        if (tower == null)
        {
            store.Add(_selectedCost);
            return;
        }

        if (_keepSelectionAfterBuild)
            CreatePreview();
        else
            CancelSelection();
    }

    private void OnCancelPressed(InputAction.CallbackContext context)
    {
        CancelSelection();
    }

    // создаём призрак башни: копию префаба с выключенными скриптами и коллайдерами.
    // Так он не стреляет, не ищет цели, не ловит луч и не считается занятым местом
    private void CreatePreview()
    {
        DestroyPreview();
        if (SelectedTowerPrefab == null)
            return;

        _preview = Instantiate(SelectedTowerPrefab, _towerParent);
        _preview.name = SelectedTowerPrefab.name;

        _previewBehaviours = _preview.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (MonoBehaviour behaviour in _previewBehaviours)
            behaviour.enabled = false;

        _previewColliders = _preview.GetComponentsInChildren<Collider>(true);
        foreach (Collider previewCollider in _previewColliders)
            previewCollider.enabled = false;

        _preview.SetActive(false);
    }

    // превращаем призрак в настоящую башню: ставим в точку клика и включаем коллайдеры со скриптами
    private GameObject PromotePreview(Vector3 position)
    {
        if (_preview == null)
            return null;

        GameObject tower = _preview;
        _preview = null;

        tower.transform.SetPositionAndRotation(position, SelectedTowerPrefab.transform.rotation);

        foreach (Collider towerCollider in _previewColliders)
        {
            if (towerCollider != null)
                towerCollider.enabled = true;
        }

        foreach (MonoBehaviour behaviour in _previewBehaviours)
        {
            if (behaviour != null)
                behaviour.enabled = true;
        }

        _previewColliders = null;
        _previewBehaviours = null;

        tower.SetActive(true);
        return tower;
    }

    private void SetPreviewVisible(bool isVisible)
    {
        if (_preview != null && _preview.activeSelf != isVisible)
            _preview.SetActive(isVisible);
    }

    private void DestroyPreview()
    {
        if (_preview != null)
            Destroy(_preview);

        _preview = null;
        _previewBehaviours = null;
        _previewColliders = null;
    }

    // точка пола под курсором
    private bool TryGetGroundPoint(out Vector3 point)
    {
        point = default;

        Camera camera = ResolveCamera();
        if (camera == null || Mouse.current == null)
            return false;

        Ray ray = camera.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, _maxRayDistance, _groundMask, QueryTriggerInteraction.Ignore))
            return false;

        point = hit.point;
        return true;
    }

    // высота башни = уровень пола
    private Vector3 ClampToFloor(Vector3 point)
    {
        point.y = _snapToFloor ? _floorLevel : Mathf.Max(point.y, _floorLevel);
        return point;
    }

    // есть ли в области постройки другая башня
    private bool IsOccupied(Vector3 position)
    {
        if (_occupiedMask.value == 0 || _occupiedCheckSize.sqrMagnitude <= 0f)
            return false;

        Vector3 half = _occupiedCheckSize * 0.5f;
        Vector3 center = position + Vector3.up * half.y;
        return Physics.CheckBox(center, half, Quaternion.identity, _occupiedMask, QueryTriggerInteraction.Collide);
    }

    private Camera ResolveCamera()
    {
        if (_camera == null)
            _camera = Camera.main;

        return _camera;
    }

    private void SetActionsEnabled(bool isEnabled)
    {
        if (_buildAction == null || _cancelAction == null)
            return;

        if (isEnabled)
        {
            _buildAction.Enable();
            _cancelAction.Enable();
        }
        else
        {
            _buildAction.Disable();
            _cancelAction.Disable();
        }
    }

    private void DisposeActions()
    {
        if (_buildAction != null)
        {
            _buildAction.performed -= OnBuildPressed;
            _buildAction.Dispose();
            _buildAction = null;
        }

        if (_cancelAction != null)
        {
            _cancelAction.performed -= OnCancelPressed;
            _cancelAction.Dispose();
            _cancelAction = null;
        }
    }
}
