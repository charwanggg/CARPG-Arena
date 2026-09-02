using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;


public class ReactionHitToken : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler    
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public bool isPhantom;
    public float speed;
    public Transform container;
    public IHitBit HitBit => hb;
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
    private ReactionCanvas rc;

    private Hero currDisplayingFor;

    private readonly Dictionary<Hero, GameObject> HeroToToken = new();
    void Awake()
    {
        originalScale = transform.localScale;

        originalColor = frame.GetComponentInChildren<Image>().color;
        targetScale = originalScale;
        frame.SetActive(false);

        frame.SetActive(false);
    }
    public void Initialize(PlayerController p, IHitBit hitBit, ReactionCanvas r)
    {
        if (pc != null)
        {
            pc.OnHeroChange -= DisplayFor;
        }

        hb = hitBit;
        pc = p;   
        rc = r;

        currDisplayingFor = pc.AssignedCharacter;
        pc.OnHeroChange += DisplayFor;
    }

    private void OnDestroy()
    {
        if (pc != null)
        {
            pc.OnHeroChange -= DisplayFor;
        }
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
            cg.alpha = Mathf.Lerp(0.1f, 0.7f, t);
        }
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Time.deltaTime * scaleSpeed
        );
    }

    public void DisplayFor(Hero h)
    {
        currDisplayingFor = h;

        if (hb is SingleTargetHit singleTargetHit)
        {
            gameObject.SetActive(ReferenceEquals(singleTargetHit.Target, h));
            isPhantom = false;
        }
        else if (hb is AOEHit aoeHit)
        {
            gameObject.SetActive(true);
            isPhantom = h == null || !aoeHit.Threatens(h);
        }

        if (!isPhantom)
        {
            cg.alpha = 1f;
        }

        foreach (KeyValuePair<Hero, GameObject> pair in HeroToToken)
        {
            if (pair.Value != null)
            {
                pair.Value.SetActive(ReferenceEquals(pair.Key, h));
            }
        }
    }

    public void SetReaction(Reaction r)
    {
        GameObject token = Instantiate(r.Token, container);
        token.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
        token.transform.SetParent(container);
        token.SetActive(ReferenceEquals(r.Reactor, currDisplayingFor));

        if (r.Reactor is Hero h)
        {
            if (HeroToToken.TryGetValue(h, out GameObject t))
            {
                Destroy(t);
            }
            HeroToToken[h] = token;
        }
        
    }

    public void RemoveReactionFor(Hero h)
    {
        if (HeroToToken.TryGetValue(h, out GameObject t))
        {
            Destroy(t);
        }
        HeroToToken[h] = null;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        frame.SetActive(true);
        if (!selected)
            targetScale = originalScale * hoverScale;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!selected) {
            targetScale = originalScale;
            frame.SetActive(false);
        }
    }

    public void Select()
    {
        selected = true;
        frame.SetActive(true);
        targetScale = originalScale * clickScale;

        SetFrameColor(selectedColor);
        pc.SetCurrReactingTo(hb);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        rc.Select(HitBit);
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
