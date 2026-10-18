using TMPro;
using UnityEngine;

[DefaultExecutionOrder(1000)]
public class ActionCountPopUp : WorldPopUp
{
    [SerializeField] private TextMeshProUGUI bluetext;
    [SerializeField] private TextMeshProUGUI redtext;

    public void InitializeActionCountChange(int change, Vector3 worldAnchor, Camera worldCamera, Canvas canvas)
    {
        bluetext.gameObject.SetActive(false);
        redtext.gameObject.SetActive(false);
        TextMeshProUGUI selectedText = change > 0 ? bluetext : redtext;
        selectedText.gameObject.SetActive(true);
        selectedText.text = (change > 0 ? "+" : "-") + Mathf.Abs(change) + "<sprite name=\"actionenergy\">";
        Vector2 randomOffset = 60f * new Vector2(0, Random.Range(-1f, 0f));
        Initialize(worldAnchor, worldCamera, canvas, -1f, 1f, randomOffset);
    }
}
