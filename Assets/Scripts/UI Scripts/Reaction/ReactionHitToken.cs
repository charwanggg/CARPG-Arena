using System.Collections;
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
    [SerializeField] private GameObject hitToken;
    [SerializeField] private CustomHorizontalLayout chl;
    [SerializeField] private AnimationCurve hitTokenDropCurve;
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
    private readonly Dictionary<Hero, AddTokenTrail> HeroToTrail = new();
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
        chl.Add(hitToken);
        if (hitBit.IsDeft)
        {
            AddToken();
        }
        DisplayFor(currDisplayingFor);
        //AddToken();
    }

    public void AddToken()
    {
        GameObject token = Instantiate(hitToken, chl.transform);
        chl.Add(token);
    }

    public void AddTokenWithAnimation()
    {
        GameObject token = Instantiate(hitToken, chl.transform);

        chl.Add(token);
        StartCoroutine(AddTokenCoroutine(token.transform.GetChild(0).gameObject));
    }

    private IEnumerator AddTokenCoroutine(GameObject token)
    {
        float elapsed = 0f;
        const float duration = 0.25f;
        Vector3 startPosition = new Vector3(30f, 40f, 0f);

        token.transform.localPosition = startPosition;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            t = hitTokenDropCurve.Evaluate(t);
            token.transform.localPosition = Vector3.Lerp(
                startPosition,
                Vector3.zero,
                t
            );
            yield return null;
        }

        token.transform.localPosition = Vector3.zero;
    }

    private void OnDestroy()
    {
        if (pc != null)
        {
            pc.OnHeroChange -= DisplayFor;
        }

        CancelAddTokenTrails();
    }

    public void CancelAddTokenTrails()
    {
        foreach (AddTokenTrail trail in HeroToTrail.Values)
        {
            if (trail != null && !trail.Arrived)
            {
                trail.Stop();
            }
        }

        HeroToTrail.Clear();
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

        foreach (KeyValuePair<Hero, AddTokenTrail> pair in HeroToTrail)
        {
            if (!ReferenceEquals(pair.Key, h)
                && pair.Value != null
                && !pair.Value.Arrived)
            {
                pair.Value.Stop();
            }
        }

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
        if (r.Reactor is not Hero h)
        {
            return;
        }

        StopTrailFor(h);

        if (HeroToToken.TryGetValue(h, out GameObject previousToken))
        {
            Destroy(previousToken);
        }

        GameObject token = Instantiate(r.Token, container);
        token.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
        HeroToToken[h] = token;

        if (ReferenceEquals(h, currDisplayingFor))
        {
            AddTokenTrail trail = rc.PlayAddTokenTrail(token);
            if (trail != null)
            {
                HeroToTrail[h] = trail;
            }
        }
        else
        {
            token.SetActive(false);
        }
    }

    public void RemoveReactionFor(Hero h)
    {
        if (h == null)
        {
            return;
        }

        HeroToToken.TryGetValue(h, out GameObject token);

        if (ReferenceEquals(h, currDisplayingFor))
        {
            if (HeroToTrail.TryGetValue(h, out AddTokenTrail trail)
                && trail != null
                && !trail.Arrived)
            {
                rc.PlayRemovalBurst(trail.transform.position);
            }
            else if (token != null)
            {
                rc.PlayRemovalBurst(token.transform.position);
            }
        }

        StopTrailFor(h);

        if (token != null)
        {
            Destroy(token);
        }
        HeroToToken[h] = null;
    }

    private void StopTrailFor(Hero h)
    {
        if (!HeroToTrail.TryGetValue(h, out AddTokenTrail trail))
        {
            return;
        }

        if (trail != null && !trail.Arrived)
        {
            trail.Stop();
        }

        HeroToTrail.Remove(h);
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
