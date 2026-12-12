using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Связка «кнопка в UI → клик по точке на карте → постройка башни».
/// <para>
/// Цикл: кнопка магазина вызывает <see cref="SelectTower"/>, менеджер запоминает префаб
/// и его цену, затем по клику мыши ищет <see cref="TowerSlot"/> и строит башню,
/// списывая ресурсы через <see cref="Store.TrySpend"/>. Пока башня выбрана,
/// клики по UI игнорируются, поэтому нажатия на панель не строят башни.
/// </para>
/// </summary>
[DisallowMultipleComponent]
public class TowerBuildManager : MonoBehaviour
{
    [Tooltip("Камера, из которой пускается луч. Если не задана — берётся Camera.main.")]
    [SerializeField] private Camera _camera;

    [Tooltip("Слои, по которым ищутся слоты. Оставьте все, если слоты лежат на разных слоях.")]
    [SerializeField] private LayerMask _slotMask = ~0;

    [Tooltip("Максимальная дистанция луча от камеры до слота.")]
    [SerializeField] private float _maxRayDistance = 500f;

    [Tooltip("Клавиша отмены выбора башни. Поставьте None, чтобы отключить.")]
    [SerializeField] private KeyCode _cancelKey = KeyCode.Escape;

    [Tooltip("Оставлять башню выбранной после постройки, чтобы ставить несколько подряд.")]
    [SerializeField] private bool _keepSelectionAfterBuild;

    private int _selectedCost;

    /// <summary>Единственный менеджер постройки в сцене.</summary>
    public static TowerBuildManager Instance { get; private set; }

    /// <summary>Выбранный префаб башни или <c>null</c>, если ничего не выбрано.</summary>
    public GameObject SelectedTowerPrefab { get; private set; }

    /// <summary>Цена выбранной башни в ресурсах.</summary>
    public int SelectedCost => _selectedCost;

    /// <summary>Есть ли активный выбор башни.</summary>
    public bool HasSelection => SelectedTowerPrefab != null;

    /// <summary>Срабатывает при выборе или отмене выбора. Аргумент — выбранный префаб или <c>null</c>.</summary>
    public event Action<GameObject> SelectionChanged;

    private void Awake()
    {
        // Второй экземпляр в сцене не нужен: он будет перехватывать клики.
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (!HasSelection)
            return;

        if (_cancelKey != KeyCode.None && Input.GetKeyDown(_cancelKey))
        {
            CancelSelection();
            return;
        }

        // Правый клик тоже отменяет выбор — привычное поведение в стратегиях.
        if (Input.GetMouseButtonDown(1))
        {
            CancelSelection();
            return;
        }

        if (!Input.GetMouseButtonDown(0))
            return;

        // Клик по панели магазина не должен превращаться в постройку.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        TryBuildUnderPointer();
    }

    /// <summary>
    /// Выбирает башню для постройки. Вызывается из кнопки магазина.
    /// </summary>
    /// <param name="towerPrefab">Префаб башни. Цена берётся из <see cref="Tower_Stats"/> на префабе.</param>
    public void SelectTower(GameObject towerPrefab)
    {
        if (towerPrefab == null)
            return;

        var stats = towerPrefab.GetComponentInChildren<Tower_Stats>(true);
        if (stats == null)
        {
            Debug.LogWarning($"[TowerBuildManager] У префаба '{towerPrefab.name}' нет Tower_Stats — цену взять неоткуда.", this);
            return;
        }

        SelectedTowerPrefab = towerPrefab;
        _selectedCost = stats.BuildCost;
        SelectionChanged?.Invoke(SelectedTowerPrefab);
    }

    /// <summary>Снимает выбор башни.</summary>
    public void CancelSelection()
    {
        if (!HasSelection)
            return;

        SelectedTowerPrefab = null;
        _selectedCost = 0;
        SelectionChanged?.Invoke(null);
    }

    private void TryBuildUnderPointer()
    {
        Camera camera = ResolveCamera();
        if (camera == null)
            return;

        Ray ray = camera.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, _maxRayDistance, _slotMask, QueryTriggerInteraction.Collide))
            return;

        TowerSlot slot = hit.collider.GetComponentInParent<TowerSlot>();
        if (slot == null || !slot.CanBuild)
            return;

        Store store = Store.Instance;
        if (store == null)
        {
            Debug.LogWarning("[TowerBuildManager] На сцене нет Store — ресурсы не с кого списывать.", this);
            return;
        }

        // Сначала проверяем и списываем ресурсы, потом строим: CanBuild гарантирует,
        // что Build не вернёт null, поэтому возврат денег не нужен.
        if (!store.TrySpend(_selectedCost))
            return;

        if (slot.Build(SelectedTowerPrefab) == null)
        {
            store.Add(_selectedCost);
            return;
        }

        if (!_keepSelectionAfterBuild)
            CancelSelection();
    }

    private Camera ResolveCamera()
    {
        if (_camera != null)
            return _camera;

        _camera = Camera.main;
        return _camera;
    }
}
