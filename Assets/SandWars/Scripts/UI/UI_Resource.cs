using System.Data.SqlTypes;
using TMPro;
using UnityEngine;

public class UI_Resource : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI text;

    private bool _subscribed;

    void Start()
    {
        if (text == null)
            text = GetComponent<TextMeshProUGUI>();

        if (text != null)
            text.text = "0";

        // подписка в Start, поэтому и отписываемся по флагу: OnDestroy может прийти без Start
        Store.ResUpdate += UpdateText;
        _subscribed = true;
    }

    private void OnDestroy()
    {
        if (!_subscribed) return;

        Store.ResUpdate -= UpdateText;
        _subscribed = false;
    }

    // Update is called once per frame
    private void UpdateText(int receviedRes)
    {
        int res = receviedRes;
        if (text != null)
            text.text = $"{res}";
    }
}
