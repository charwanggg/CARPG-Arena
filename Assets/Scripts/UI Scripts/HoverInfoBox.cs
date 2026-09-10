using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class HoverInfoBox : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI actionSTMText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private Image lockImage;
    [SerializeField] private Sprite lockedSprite;
    [SerializeField] private Sprite unlockedSprite;
    [SerializeField, Min(0f)] private float closeDelay = 0.15f;
    [SerializeField] private float hoverInfoY = 40f;
    [SerializeField] private int sortingOrder = 16;

    public bool IsOpen => isOpen;
    public bool Locked => locked;

    private bool isOpen;
    private bool locked;
    private bool closeOnUnlock;
    private Coroutine delayedClose;
    private RectTransform rectTransform;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();

        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = gameObject.AddComponent<Canvas>();
        }

        canvas.overrideSorting = true;
        canvas.sortingOrder = sortingOrder;

        CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        lockImage.sprite = unlockedSprite;
    }

    public void Open()
    {
        CancelPendingClose();

        if (isOpen) return;

        isOpen = true;
        gameObject.SetActive(true);
    }

    public void Close()
    {
        CancelDelayedCloseCoroutine();

        if (Locked)
        {
            closeOnUnlock = true;
            return;
        }

        isOpen = false;
        gameObject.SetActive(false);
    }

    public void CloseAfterDelay()
    {
        if (!IsOpen || delayedClose != null)
        {
            return;
        }

        delayedClose = StartCoroutine(CloseAfterDelayRoutine());
    }

    public void CancelPendingClose()
    {
        CancelDelayedCloseCoroutine();
        closeOnUnlock = false;
    }

    public void SetUpInfo(string name, string actionSTM, string description)
    {
        if (Locked) return;

        nameText.text = name;
        actionSTMText.text = actionSTM;
        descriptionText.text = description;
    }

    public void GoToPosition(Vector3 position)
    {
        if (Locked) return;
        position.y = hoverInfoY;
        rectTransform.anchoredPosition = position;
    }

    public void SetLock(bool shouldLock)
    {
        if (!IsOpen) return;

        locked = shouldLock;
        lockImage.sprite = locked ? lockedSprite : unlockedSprite;

        if (locked)
        {
            CancelPendingClose();
        }
        else if (closeOnUnlock)
        {
            closeOnUnlock = false;
            Close();
        }
    }

    private IEnumerator CloseAfterDelayRoutine()
    {
        yield return new WaitForSecondsRealtime(closeDelay);
        delayedClose = null;
        Close();
    }

    private void CancelDelayedCloseCoroutine()
    {
        if (delayedClose == null) return;

        StopCoroutine(delayedClose);
        delayedClose = null;
    }


}
