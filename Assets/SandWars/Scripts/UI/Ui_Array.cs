using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_Array : MonoBehaviour
{
    public static UI_Array instance;
    
    [SerializeField] private GameObject Aim;
    [SerializeField] private GameObject SkeletonTimer;
    [SerializeField] private GameObject DestroyBaseScreen;
    [SerializeField] private GameObject PlayerHP;
    [SerializeField] private GameObject CoreHP;
    [SerializeField] private GameObject ResourceCount;

    private void Awake()
    {
        instance = this;
    }
    public void OnOffAllUIElement()
    {
        Aim.SetActive(!Aim.activeSelf);
        SkeletonTimer.SetActive(!SkeletonTimer.activeSelf);
        DestroyBaseScreen.SetActive(!DestroyBaseScreen.activeSelf);
        PlayerHP.SetActive(!PlayerHP.activeSelf);
        CoreHP.SetActive(!CoreHP.activeSelf);
        ResourceCount.SetActive(!ResourceCount.activeSelf);
    }
    public void OnOffAim()
    {
        Aim.SetActive(!Aim.activeSelf);
    }
    public void OnOffSkeletonTimer()
    {
        SkeletonTimer.SetActive(!SkeletonTimer.activeSelf);
    }
    public void OnOffDestroyBaseScreen()
    {
        DestroyBaseScreen.SetActive(!DestroyBaseScreen.activeSelf);
    }
    public void OnOffPlayerHP()
    {
        PlayerHP.SetActive(!PlayerHP.activeSelf);
    }
    public void OnOffCoreHP()
    {
        CoreHP.SetActive(!CoreHP.activeSelf);
    }
    public void OnOffResourceCount()
    {
        ResourceCount.SetActive(!ResourceCount.activeSelf);
    }


}
