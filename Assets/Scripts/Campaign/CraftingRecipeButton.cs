using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CraftingRecipeButton : OutlineSelectButton
{
    [SerializeField] private Image outputIcon;
    [SerializeField] private TextMeshProUGUI quantityText;
    [SerializeField] private TextMeshProUGUI nameText;

    public void SetOutput(Sprite icon, Color color, int quantity, string name = "")
    {
        outputIcon.sprite = icon;
        outputIcon.color = color;
        outputIcon.enabled = icon != null;
        quantityText.text = quantity.ToString();
        nameText.text = name;

    }
}
