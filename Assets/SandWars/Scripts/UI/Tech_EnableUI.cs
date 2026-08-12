using System;
using UnityEngine;

public class Tech_EnableUI : MonoBehaviour, IInteractable
{
    [SerializeField] private GameObject _panel;

    public static event Action UI_Active;

    private void Start()
    {
        _panel.SetActive(false);
    }
    public void Interact()
    {
        _panel.SetActive(!_panel.activeSelf);
        UI_Active?.Invoke();
    }


}
