using System.Data.SqlTypes;
using TMPro;
using UnityEngine;

public class UI_Resource : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI text;
    void Start()
    {
        text = GetComponent<TextMeshProUGUI>();
        text.text = "0";
        Store.ResUpdate += UpdateText;
    }

    // Update is called once per frame
    private void UpdateText(int receviedRes)
    {
        int res = receviedRes;
        text.text = $"{res}";
    }
}
