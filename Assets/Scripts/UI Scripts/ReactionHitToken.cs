using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;


public class ReactionHitToken : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler    
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public bool isPhantom;
    public float speed;
    public Transform container;
    private IHitBit hb;
    private PlayerController pc;
    [SerializeField] private CanvasGroup cg;
    [Header("References")]
    [SerializeField] private GameObject frame;
    [Header("Selection Feedback")]
    [SerializeField] private Color selectedColor = Color.yellow;
    [SerializeField] private float clickScale = 0.9f;
    [SerializeField] private float hoverScale = 1.1f;
    [SerializeField] private float scaleSpeed = 10f;
    private Vector3 originalScale;
    private Color originalColor;
    private bool selected;
    private Vector3 targetScale;
    void Awake()
    {
        originalScale = transform.localScale;

        originalColor = frame.GetComponentInChildren<Image>().color;
        targetScale = originalScale;
        frame.SetActive(false);

        frame.SetActive(false);
    }
    public void Initialize(PlayerController p, IHitBit hitBit)
    {
        hb = hitBit;
        pc = p;   
    }
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (isPhantom)
        {
            float t = Mathf.Clamp(Mathf.Sin(Time.time * speed) * 0.8f + 1f, 0f, 1f); // 0 → 1
            cg.alpha = Mathf.Lerp(0.1f, 1f, t);
        }
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Time.deltaTime * scaleSpeed
        );

        if (selected && Input.GetMouseButtonDown(0))
        {
            if (!IsPointerOverThis)
                Deselect();
        }
    }

    public void Insert(GameObject reactionToken)
    {
        if (container.childCount > 0)
        {
            Destroy(container.GetChild(0));
        }
        reactionToken.transform.SetParent(container);
    }

    public void RemoveReactToken()
    {
        if (container.childCount > 0)
        {
            Destroy(container.GetChild(0).gameObject);
        }
    }

    private bool IsPointerOverThis = false;
    public void OnPointerEnter(PointerEventData eventData)
    {
        IsPointerOverThis = true;
        frame.SetActive(true);
        if (!selected)
            targetScale = originalScale * hoverScale;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        IsPointerOverThis = false;
        if (!selected) {
            targetScale = originalScale;
            frame.SetActive(false);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OnClick();
    }
    public void OnClick()
    {
        selected = true;
        frame.SetActive(true);
        targetScale = originalScale * clickScale;

        SetFrameColor(selectedColor);
        pc.SetCurrReactingTo(hb);
    }
    public void Deselect()
    {
        selected = false;
        frame.SetActive(false);

        SetFrameColor(originalColor);
    }

    public void SetFrameColor(Color c)
    {
        foreach (Image i in frame.GetComponentsInChildren<Image>())
        {
            i.color = c;
        }
    }
}
