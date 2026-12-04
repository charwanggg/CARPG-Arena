using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventorySlot : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    ISelectHandler,
    IDeselectHandler
{
    [Header("Slot")]
    [SerializeField] private Image outline;
    [SerializeField] private Image icon;
    [SerializeField] private TextMeshProUGUI quantityText;

    [Header("Hover")]
    [SerializeField, Min(0f)] private float outlineAnimationSpeed = 12f;
    [SerializeField, Range(0.9f, 1f)] private float completedFillThreshold = 0.99f;
    [SerializeField, Min(0f)] private float hoverHandoffGracePeriod = 0.1f;

    [Header("Info Box")]
    [SerializeField] private GameObject infoBox;
    [SerializeField] private TextMeshProUGUI itemName;
    [SerializeField] private TextMeshProUGUI itemType;
    [SerializeField] private TextMeshProUGUI itemDescription;
    [SerializeField] private Button button;
    [SerializeField] private int infoBoxSortingOrder = 100;

    private ItemDefinition currentItem;
    private bool hasItem => currentItem != null;
    private bool slotHovered;
    private bool infoBoxHovered;
    private float hoverHandoffTimeRemaining;
    private Canvas infoBoxCanvas;
    private bool infoBoxHoverEventsConfigured;

    private bool IsHovered =>
        slotHovered || infoBoxHovered || hoverHandoffTimeRemaining > 0f;

    private void Awake()
    {
        button.onClick.AddListener(UseCurrentItem);
        outline.fillAmount = 0f;
        ConfigureInfoBoxCanvas();
        SetInfoBoxVisible(false);
    }

    private void UseCurrentItem()
    {
        SinglePlayerCampaignManager.Instance?.TryUseItem(currentItem);
    }

    private void Update()
    {
        if (!slotHovered && !infoBoxHovered && hoverHandoffTimeRemaining > 0f)
            hoverHandoffTimeRemaining -= Time.unscaledDeltaTime;

        float targetFill = hasItem && IsHovered ? 1f : 0f;
        outline.fillAmount = Mathf.Lerp(
            outline.fillAmount,
            targetFill,
            Time.deltaTime * outlineAnimationSpeed
        );

        if (targetFill > 0f && outline.fillAmount >= completedFillThreshold)
            outline.fillAmount = 1f;
        else if (targetFill == 0f && outline.fillAmount <= 1f - completedFillThreshold)
            outline.fillAmount = 0f;

        SetInfoBoxVisible(hasItem && IsHovered && outline.fillAmount >= 1f);
    }

    public void SetItem(ItemDefinition itemDefinition, int quantity)
    {
        currentItem = itemDefinition;
        if (!hasItem)
        {
            SetEmpty();
            return;
        }

        icon.sprite = itemDefinition.Icon;
        icon.enabled = true;
        quantityText.text = quantity.ToString();

        itemName.text = itemDefinition.DisplayName;
        itemType.text = itemDefinition.TypeString;
        itemDescription.text = itemDefinition.description;

        button.gameObject.SetActive(PlayerInventory.IsConsumable(itemDefinition.Category));
    }

    public void SetEmpty()
    {
        currentItem = null;
        ResetHoverState();
        outline.fillAmount = 0f;
        icon.sprite = null;
        icon.enabled = false;
        quantityText.text = "";
        itemName.text = "";
        itemType.text = "";
        itemDescription.text = "";
        button.gameObject.SetActive(false);
        SetInfoBoxVisible(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hasItem)
        {
            slotHovered = true;
            hoverHandoffTimeRemaining = 0f;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        slotHovered = false;
        BeginHoverHandoff();
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (hasItem)
        {
            slotHovered = true;
            hoverHandoffTimeRemaining = 0f;
        }
    }

    public void OnDeselect(BaseEventData eventData)
    {
        slotHovered = false;
        BeginHoverHandoff();
    }

    public void OnInfoBoxPointerEnter()
    {
        if (!hasItem)
            return;

        infoBoxHovered = true;
        hoverHandoffTimeRemaining = 0f;
    }

    public void OnInfoBoxPointerExit()
    {
        infoBoxHovered = false;
        BeginHoverHandoff();
    }

    private void ConfigureInfoBoxCanvas()
    {
        if (infoBox == null)
            return;

        infoBoxCanvas = infoBox.GetComponent<Canvas>();
        if (infoBoxCanvas == null)
            infoBoxCanvas = infoBox.AddComponent<Canvas>();

        infoBoxCanvas.overrideSorting = true;
        infoBoxCanvas.sortingOrder = infoBoxSortingOrder;

        GraphicRaycaster raycaster = infoBox.GetComponent<GraphicRaycaster>();
        if (raycaster == null)
            infoBox.AddComponent<GraphicRaycaster>();

        CanvasGroup canvasGroup = infoBox.GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        ConfigureInfoBoxHoverEvents();
    }

    private void SetInfoBoxVisible(bool visible)
    {
        if (infoBox == null || infoBox.activeSelf == visible)
            return;

        infoBox.SetActive(visible);

        // A nested override-sorting canvas renders above every sibling slot.
        if (visible)
            ConfigureInfoBoxCanvas();
    }

    private void OnDisable()
    {
        ResetHoverState();
        outline.fillAmount = 0f;
        SetInfoBoxVisible(false);
    }

    private void BeginHoverHandoff()
    {
        if (!slotHovered && !infoBoxHovered)
            hoverHandoffTimeRemaining = hoverHandoffGracePeriod;
    }

    private void ResetHoverState()
    {
        slotHovered = false;
        infoBoxHovered = false;
        hoverHandoffTimeRemaining = 0f;
    }

    private void ConfigureInfoBoxHoverEvents()
    {
        if (infoBoxHoverEventsConfigured)
            return;

        EventTrigger eventTrigger = infoBox.GetComponent<EventTrigger>();
        if (eventTrigger == null)
            eventTrigger = infoBox.AddComponent<EventTrigger>();

        EventTrigger.Entry enterEntry = new()
        {
            eventID = EventTriggerType.PointerEnter
        };
        enterEntry.callback.AddListener(_ => OnInfoBoxPointerEnter());
        eventTrigger.triggers.Add(enterEntry);

        EventTrigger.Entry exitEntry = new()
        {
            eventID = EventTriggerType.PointerExit
        };
        exitEntry.callback.AddListener(_ => OnInfoBoxPointerExit());
        eventTrigger.triggers.Add(exitEntry);

        infoBoxHoverEventsConfigured = true;
    }
}
