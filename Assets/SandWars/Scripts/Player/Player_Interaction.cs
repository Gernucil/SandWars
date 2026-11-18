using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Player_Interaction : Trigger
{
    private List<IInteractable> _interactiveList;

    public static event Action IsDisableMovement;

    private void Start()
    {
        _interactiveList = new List<IInteractable>();
        Tech_EnableUI.UI_Active += DisableMovement;
        _interfaceName = "IInteractable";
    }
    protected override void OnEnter(GameObject other)
    {
        _interactiveList.Add(TryGetInterface(other));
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
        
        interact = other.GetComponentInChildren<IInteractable>();
        return interact;
    }

    private void LateUpdate()
    {
        if (_interactiveList.Count == 0) return;

        Cleaning.CleanupList(_interactiveList);

        if (_interactiveList != null && Input.GetKeyDown(KeyCode.E)) // на данный момент обращение идёт конкретно к первому элементу списка,
            _interactiveList.FirstOrDefault().Interact();           // позже надо подкрутить к этому переключение между элементами с помощью вращения колёсика мышки
    }

    private void DisableMovement()
    {
        IsDisableMovement?.Invoke();
    }


    private void OnDisable()
    {
        Tech_EnableUI.UI_Active -= DisableMovement;
    }

    private void OnDestroy()
    {
        Tech_EnableUI.UI_Active -= DisableMovement;
    }
}
