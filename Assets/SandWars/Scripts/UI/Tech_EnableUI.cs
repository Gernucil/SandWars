using System;
using UnityEngine;

/// <summary>Точка взаимодействия, которая открывает и закрывает панель технологий. E — переключить, Escape — закрыть.</summary>
public class Tech_EnableUI : MonoBehaviour, IInteractable, ICloseable
{
    [SerializeField] private GameObject _panel;

    /// <summary>Панель открылась или закрылась (true — открыта).</summary>
    public static event Action<bool> PanelStateChanged;

    /// <summary>Открыта ли панель сейчас.</summary>
    public bool IsOpen => _panel != null && _panel.activeSelf;

    private void Start()
    {
        TowerBuildManager.Instance.CloseWindow += Close;
        if (_panel != null)
            _panel.SetActive(false);
    }

    /// <summary>Переключает панель (E).</summary>
    public void Interact()
    {
        SetOpen(!IsOpen);
    }

    /// <summary>Закрывает панель, если она открыта (Escape).</summary>
    public void Close()
    {
        SetOpen(false);
    }

    private void SetOpen(bool isOpen)
    {
        if (_panel == null || _panel.activeSelf == isOpen)
            return;

        _panel.SetActive(isOpen);
        PanelStateChanged?.Invoke(isOpen);
    }

    private void OnDisable()
    {
        TowerBuildManager.Instance.CloseWindow -= Close;
    }

    private void OnDestroy()
    {
        TowerBuildManager.Instance.CloseWindow -= Close;
    }
}
