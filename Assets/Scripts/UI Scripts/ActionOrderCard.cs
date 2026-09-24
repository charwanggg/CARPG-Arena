using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;

public class ActionOrderCard : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler,
    IPointerClickHandler
{  
    [Header("References")]
    public RectTransform rect;
    public UnityEngine.UI.Image pfp;
    [SerializeField] private Image background;
    public TextMeshProUGUI actionCountText;
    public CanvasGroup canvasGroup;
    [SerializeField] private Image colored;
    [SerializeField] private Color team0Color;
    [SerializeField] private Color team1Color;

    [Header("Colors")]
    [SerializeField] private Color defaultColor = Color.white;
    [SerializeField] private Color hoveredColor = new Color(0.85f, 0.85f, 0.85f, 1f);
    [SerializeField] private Color pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
    [SerializeField, Min(0f)] private float colorTransitionSpeed = 12f;

    public float Height => rect.rect.height;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    
    private TurnEvent turn;
    private PlayerController pc;
    private bool hovered;
    private bool pressed;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        if (background == null)
            background = GetComponent<Image>();

        SetColor(defaultColor);
    }

    private void Update()
    {
        Color targetColor = pressed
            ? pressedColor
            : hovered ? hoveredColor : defaultColor;
        float t = 1f - Mathf.Exp(-colorTransitionSpeed * Time.unscaledDeltaTime);

        if (pfp != null)
            pfp.color = Color.Lerp(pfp.color, targetColor, t);
        if (background != null)
            background.color = Color.Lerp(background.color, targetColor, t);
    }

    public void Initialize(PlayerController playerController, TurnEvent t)
    {
        pc = playerController;
        turn = t;
        if (t is CharacterTurn ct)
        {
            int teamID = ct.character.TeamID;
            if (teamID == 0)
            {
                colored.color = team0Color;
            }
            else
            {
                colored.color = team1Color;
            }
        }
        UpdateActionCount();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (turn is not CharacterTurn characterTurn) return;

        pc.PlayerCamera.PanTo(characterTurn.character);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            pressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
    }

    private void OnDisable()
    {
        hovered = false;
        pressed = false;
        SetColor(defaultColor);
    }

    private void SetColor(Color color)
    {
        if (pfp != null)
            pfp.color = color;
        if (background != null)
            background.color = color;
    }

    public void UpdateActionCount()
    {
        if (turn is CharacterTurn ct)
        {
            pfp.sprite = ct.character.Icon;
            actionCountText.text = ct.character.ActionCount.ToString();
        }
    }

    public void BeginRemove(float duration)
    {
        if (!gameObject.activeInHierarchy) return;
        StartCoroutine(RemoveCoroutine(duration));
    }
    private IEnumerator RemoveCoroutine(float duration)
    {
        Vector2 start = rect.anchoredPosition;
        Vector2 target = rect.anchoredPosition + new Vector2(-120, 0);
        float startAlpha = canvasGroup.alpha;
        float t = 0;
        while (t < 1)
        {
            t += Time.unscaledDeltaTime / duration; 
            rect.anchoredPosition = Vector2.Lerp(start, target, Mathf.SmoothStep(0, 1, t)); 
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0, t / duration);
            yield return null;
        }
        Destroy(gameObject);
    }
    public void BeginAnimate(Vector2 target, Vector3 targetScale, float duration)
    {
        if (!gameObject.activeInHierarchy) return;
        StartCoroutine(AnimateCoroutine(target, targetScale, duration));
    }

    private IEnumerator AnimateCoroutine(Vector2 target, Vector3 targetScale, float duration)
    {
        Vector2 start = rect.anchoredPosition;
        Vector3 startScale = rect.localScale;
        //Debug.Log(((CharacterTurn)turn).character.Name + " startScale: " + startScale + " to " + targetScale);
        float t = 0;
        while (t < 1)
        {
            t += Time.unscaledDeltaTime / duration;
            rect.anchoredPosition = Vector2.Lerp(start, target, Mathf.SmoothStep(0, 1, t));
            rect.localScale = Vector3.Lerp(startScale, targetScale, Mathf.SmoothStep(0, 1, t));
            yield return null;
        }
        rect.anchoredPosition = target;
        rect.localScale = targetScale;
    }
}
