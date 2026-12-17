using System;
using UnityEngine;

/// <summary>
/// Оружие игрока: слоты, переключение по «1» и атака по ЛКМ. Визуал слота создаётся один раз
/// и просто включается/выключается. Пока в TowerBuildManager выбрана башня, ЛКМ принадлежит постройке.
/// </summary>
public sealed class WeaponController : MonoBehaviour
{
    /// <summary>Слот оружия: визуал в руке и скрипт оружия на игроке.</summary>
    [Serializable]
    private sealed class WeaponSlot
    {
        [Tooltip("Префаб визуала: создаётся в пуле под гнездом. Может быть пустым.")]
        public GameObject VisualPrefab;

        [Tooltip("Оружие на самом игроке. Если у визуала есть BaseWeapon — используется он.")]
        public BaseWeapon OnPlayerWeapon;
    }

    [Header("Компоненты")]
    [SerializeField] private Transform _weaponSocket;
    [SerializeField] private Player_Input _input;

    [Header("Слоты (по кругу переключаются цифрой 1)")]
    [SerializeField] private WeaponSlot[] _slots;
    [SerializeField] private int _startIndex;

    private GameObject[] _visuals;
    private int _index;

    private void Awake()
    {
        if (_input == null) _input = GetComponent<Player_Input>();
        if (_weaponSocket == null) _weaponSocket = transform;

        BuildVisuals();
        _index = _slots != null && _slots.Length > 0 ? Mathf.Clamp(_startIndex, 0, _slots.Length - 1) : 0;
    }

    private void OnEnable()
    {
        if (_input == null) return;

        _input.AttackPressed += OnAttack;
        _input.SwitchWeaponPressed += OnSwitchWeapon;
    }

    private void OnDisable()
    {
        if (_input == null) return;

        _input.AttackPressed -= OnAttack;
        _input.SwitchWeaponPressed -= OnSwitchWeapon;
    }

    private void Start()
    {
        ToggleVisuals();
    }

    // создаём визуал каждого слота один раз и сразу прячем
    private void BuildVisuals()
    {
        if (_slots == null)
        {
            _visuals = Array.Empty<GameObject>();
            return;
        }

        _visuals = new GameObject[_slots.Length];
        for (int i = 0; i < _slots.Length; i++)
        {
            GameObject prefab = _slots[i]?.VisualPrefab;
            if (prefab == null) continue;

            GameObject visual = Instantiate(prefab, _weaponSocket);
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            visual.SetActive(false);
            _visuals[i] = visual;
        }
    }

    private void OnAttack()
    {
        // пока выбрана башня, ЛКМ строит, а не стреляет
        if (TowerBuildManager.Instance != null && TowerBuildManager.Instance.HasSelection)
            return;

        BaseWeapon weapon = CurrentWeapon();
        if (weapon != null)
            weapon.Attack();
    }

    private void OnSwitchWeapon()
    {
        if (_slots == null || _slots.Length == 0) return;

        _index = (_index + 1) % _slots.Length;
        ToggleVisuals();
    }

    // показываем визуал текущего слота, остальные прячем
    private void ToggleVisuals()
    {
        for (int i = 0; i < _visuals.Length; i++)
        {
            if (_visuals[i] != null)
                _visuals[i].SetActive(i == _index);
        }
    }

    // оружие текущего слота: своё у визуала, иначе то, что на игроке
    private BaseWeapon CurrentWeapon()
    {
        if (_slots == null || _slots.Length == 0) return null;

        WeaponSlot slot = _slots[_index];
        if (slot == null) return null;

        if (_visuals[_index] != null)
        {
            BaseWeapon fromVisual = _visuals[_index].GetComponentInChildren<BaseWeapon>(true);
            if (fromVisual != null) return fromVisual;
        }

        return slot.OnPlayerWeapon;
    }
}
