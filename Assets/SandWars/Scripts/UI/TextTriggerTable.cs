using NUnit;
using System;
using TMPro;
using UnityEngine;

public class TextTriggerTable : Trigger
{
    [SerializeField] private TextMeshPro _textMeshPro;
    public static event Action<Camera> PlayerCameraPosition;

    private void Start()
    {
        _textMeshPro.enabled = false;
    }
    
    protected override void OnEnter(GameObject anyObject)
    {
        _textMeshPro.enabled = true;
        PlayerCameraPosition?.Invoke(anyObject.GetComponentInChildren<Camera>());
        Env_AnimatorComponent.SetBoolAnimation("IsOpen", true);
        UI_Array.instance.OnOffAllUIElement(); // надо будет переделать обращения к базе данных UI
    }

    protected override void OnExit(GameObject anyObject)
    {
        _textMeshPro.enabled = false;
        Env_AnimatorComponent.SetBoolAnimation("IsOpen", false);
        UI_Array.instance.OnOffAllUIElement(); // надо будет переделать обращения к базе данных UI
    }
}
