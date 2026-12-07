using UnityEngine;

public class RestTabDisplay : MonoBehaviour
{
    private const int ConsumablesTab = 0;
    private const int LoadoutTab = 1;
    private const int CraftingTab = 2;

    [SerializeField] private CanvasToggler tabToggler;
    [SerializeField] private GameObject craftingTable;
    [SerializeField] private GameObject statDisplay;

    private void OnEnable()
    {
        tabToggler.onToggle += UpdateVisibility;
        UpdateVisibility(tabToggler.CurrOpenedIndex);
    }

    private void OnDisable()
    {
        tabToggler.onToggle -= UpdateVisibility;
    }

    private void UpdateVisibility(int tabIndex)
    {
        craftingTable.SetActive(tabIndex == CraftingTab);
        statDisplay.SetActive(tabIndex == ConsumablesTab || tabIndex == LoadoutTab);
    }
}
