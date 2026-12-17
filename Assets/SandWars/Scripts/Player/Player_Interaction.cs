using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Взаимодействие с объектами вокруг игрока: E — использовать, Escape — закрыть открытую панель.</summary>
public class Player_Interaction : Trigger
{
    /// <summary>Передвижение можно/нельзя включать (открылась или закрылась панель).</summary>
    public static event Action<bool> MovementEnabledChanged;

    private readonly List<IInteractable> _interactiveList = new();
    private Player_Input _input;

    private void Awake()
    {
        _interfaceName = "IInteractable";
        _input = GetComponentInParent<Player_Input>();
    }

    private void OnEnable()
    {
        Tech_EnableUI.PanelStateChanged += OnPanelStateChanged;

        if (_input == null)
            _input = FindFirstObjectByType<Player_Input>();

        if (_input != null)
        {
            _input.InteractPressed += Interact;
            _input.CancelPressed += CancelOpenPanels;
        }
    }

    private void OnDisable()
    {
        Tech_EnableUI.PanelStateChanged -= OnPanelStateChanged;

        if (_input != null)
        {
            _input.InteractPressed -= Interact;
            _input.CancelPressed -= CancelOpenPanels;
        }
    }

    protected override void OnEnter(GameObject other)
    {
        IInteractable interactable = TryGetInterface(other);
        if (interactable != null)
            _interactiveList.Add(interactable);
    }

    protected override void OnExit(GameObject other)
    {
        _interactiveList.Remove(TryGetInterface(other));
    }

    private IInteractable TryGetInterface(GameObject other)
    {
        if (other == null) return null;

        if (other.TryGetComponent(out IInteractable interact))
            return interact;

        return other.GetComponentInChildren<IInteractable>();
    }

    private void Interact()
    {
        if (_interactiveList.Count == 0) return;

        Cleaning.CleanupList(_interactiveList);
        if (_interactiveList.Count == 0) return;

        // на данный момент обращение идёт конкретно к первому элементу списка,
        // позже надо подкрутить к этому переключение между элементами с помощью вращения колёсика мышки
        _interactiveList[0].Interact();
    }

    // Escape: закрываем открытую панель рядом с игроком
    private void CancelOpenPanels()
    {
        for (int i = 0; i < _interactiveList.Count; i++)
        {
            if (_interactiveList[i] is ICloseable closeable && closeable.IsOpen)
            {
                closeable.Close();
                return;
            }
        }
    }

    private void OnPanelStateChanged(bool isOpen)
    {
        MovementEnabledChanged?.Invoke(!isOpen);
    }
}
