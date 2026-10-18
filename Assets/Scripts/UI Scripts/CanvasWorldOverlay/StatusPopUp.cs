using TMPro;
using UnityEngine;

[DefaultExecutionOrder(1000)]
public class StatusPopUp : WorldPopUp
{
    [SerializeField] private TextMeshProUGUI text;

    public void InitializeBuff(string status, Vector3 worldAnchor, Camera worldCamera, Canvas canvas)
    {
        text.text = status;
        Initialize(worldAnchor, worldCamera, canvas);
    }
}
