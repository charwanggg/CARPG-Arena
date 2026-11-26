using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class ReactionCanvas : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private PlayerController pc;
    [Header("Reaction Clash Input")]
    [SerializeField] private Transform container;
    [SerializeField] private GameObject reactionCardPrefab;
    [SerializeField] private SelectableButtonGroup buttonGroup;
    [SerializeField] private GameObject addTrail;
    [SerializeField] private GameObject removalBurst;

    [Header("Profile Area")]
    [SerializeField] private GameObject profilePrefab;
    [SerializeField] private CustomHorizontalLayout profileLayout;
    [SerializeField] private Image AttackerIcon;
    [SerializeField] private GameObject leftButton;
    [SerializeField] private GameObject rightButton;
    
    [Header("Two Halves")]
    [SerializeField] private AnimationCurve slamEntranceCurve;
    [SerializeField] private AnimationCurve opacityCurve;
    [SerializeField] private RectTransform ReactorHalf;
    [SerializeField] private RectTransform AttackerHalf;
    [SerializeField] private GameObject lockInButton;
    
    private List<ReactionInputCard> reactionInputCards;
    private int currHitInd;
    private List<GhostState> thisTurnGhostStates;
    private readonly Dictionary<Hero, ReactionProfilePic> HeroToReactionPfp = new();
    private PlayerCanvas playerCanvas;


    void Awake()
    {
        this.gameObject.SetActive(false);
    }

    public void Initialize(PlayerController pc)
    {
        this.pc = pc;
        playerCanvas = GetComponentInParent<PlayerCanvas>();
        pc.OnHeroChange += (a) =>
        {
            if (opened)
            {
                TogglePfpToHero(a);
            }
            Select(FindFirstThreateningHitBit(a));
        };
    }

    public AddTokenTrail PlayAddTokenTrail(GameObject token)
    {
        if (token == null || addTrail == null || playerCanvas == null)
        {
            if (token != null)
            {
                token.SetActive(true);
            }

            return null;
        }

        GameObject trail = Instantiate(addTrail, playerCanvas.transform);
        AddTokenTrail tokenTrail = trail.GetComponent<AddTokenTrail>();

        if (tokenTrail == null)
        {
            Destroy(trail);
            token.SetActive(true);
            return null;
        }

        RectTransform canvasRect = playerCanvas.GetComponent<RectTransform>();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            Input.mousePosition,
            playerCanvas.UICamera,
            out Vector2 start);

        Vector2 endScreenPoint = RectTransformUtility.WorldToScreenPoint(
        playerCanvas.UICamera,
        token.transform.position);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            endScreenPoint,
            playerCanvas.UICamera,
            out Vector2 end);

        end += Vector2.up * 20f;
        tokenTrail.Init(start, end, token);
        token.SetActive(false);
        return tokenTrail;
    }

    public void PlayRemovalBurst(Vector3 position)
    {
        if (removalBurst == null || playerCanvas == null)
        {
            return;
        }

        GameObject burst = Instantiate(removalBurst, playerCanvas.transform);
        burst.transform.position = position;
    }

    private bool opened;
    public void SetUpReactionCanvas(List<SimpleAction> turn, Hero h)
    {
        if (opened)
        {
            AddHero(h);
            return;
        }

        this.gameObject.SetActive(true);
        opened = true;
        AddHero(h);
        StartCoroutine(SelectInitialReactionHero());

        ClearChildren();

        AttackerIcon.sprite = turn.ElementAt(0).ActionUser.Icon;
        lockInButton.gameObject.SetActive(false);
        ReactorHalf.gameObject.SetActive(true);
        AttackerHalf.gameObject.SetActive(true);
        StartCoroutine(ReactionIntializationCoroutine(turn));
    }

    private IEnumerator SelectInitialReactionHero()
    {
        // All heroes threatened by the same action are prompted in one frame.
        // Wait until they have been added before deciding whether to switch.
        yield return null;

        if (!opened || HeroToReactionPfp.Count == 0)
        {
            yield break;
        }

        bool assignedHeroIsReacting =
            pc.AssignedCharacter != null
            && HeroToReactionPfp.ContainsKey(pc.AssignedCharacter);

        if (HeroToReactionPfp.Count == 1 || !assignedHeroIsReacting)
        {
            pc.ToggleToHero(HeroToReactionPfp.Keys.First());
        }
    }

    public void HandleHeroCommitsReaction(Hero h)
    {
        if (!HeroToReactionPfp.TryGetValue(h, out ReactionProfilePic profilePic))
        {
            return;
        }

        profileLayout.Remove(profilePic.gameObject);
        HeroToReactionPfp.Remove(h);

        bool canSwitchHeroes = HeroToReactionPfp.Count > 1;
        leftButton.SetActive(canSwitchHeroes);
        rightButton.SetActive(canSwitchHeroes);

        if (HeroToReactionPfp.Count == 0)
        {
            profileLayout.Clear();
            Close();
            return;
        }

        if (ReferenceEquals(pc.AssignedCharacter, h))
        {
            StartCoroutine(WaitBeforeToggleToHero());
        }
    }

    private IEnumerator WaitBeforeToggleToHero()
    {
        yield return new WaitForSeconds(0.25f);
        pc.ToggleToHero(HeroToReactionPfp.Keys.First());
    }

    public void AddHero(Hero h)
    {
        if (h == null || HeroToReactionPfp.ContainsKey(h))
        {
            return;
        }

        GameObject profileObject = Instantiate(profilePrefab);
        ReactionProfilePic profilePic = profileObject.GetComponent<ReactionProfilePic>();
        profilePic.Initialize(h);

        HeroToReactionPfp.Add(h, profilePic);
        profileLayout.Add(profileObject);

        RefreshProfileOpacity();

        bool canSwitchHeroes = HeroToReactionPfp.Count > 1;
        leftButton.SetActive(canSwitchHeroes);
        rightButton.SetActive(canSwitchHeroes);
    }

    public void TogglePfpToHero(Hero h)
    {
        if (!HeroToReactionPfp.TryGetValue(h, out ReactionProfilePic selectedProfilePic))
        {
            return;
        }

        selectedProfilePic.transform.SetAsLastSibling();

        foreach (KeyValuePair<Hero, ReactionProfilePic> pair in HeroToReactionPfp)
        {
            pair.Value.SetOpaque(ReferenceEquals(pair.Key, h));
        }
    }

    private void RefreshProfileOpacity()
    {
        if (pc.AssignedCharacter != null
            && HeroToReactionPfp.TryGetValue(pc.AssignedCharacter, out ReactionProfilePic selectedProfilePic))
        {
            selectedProfilePic.transform.SetAsLastSibling();
        }

        foreach (KeyValuePair<Hero, ReactionProfilePic> pair in HeroToReactionPfp)
        {
            pair.Value.SetOpaque(ReferenceEquals(pair.Key, pc.AssignedCharacter));
        }
    }

    public void SelectNext()
    {
        Select(currHitInd + 1);
    }

    public void Close()
    {
        CancelAddTokenTrails();
        opened = false;
        this.gameObject.SetActive(false);
    }

    public void SelectNextNotReacted()
    {
        List<ReactionHitToken> allTokens = new();
        foreach (ReactionInputCard ric in reactionInputCards)
        {
            foreach (ReactionHitToken rht in ric.reactHitTokens)
            {
                allTokens.Add(rht);
                rht.Deselect(); // clear previous selection
            }
        }

        int count = allTokens.Count;
        if (count == 0)
            return;

        int startInd = currHitInd % count;
        int checkInd = startInd;

        do
        {
            ReactionHitToken rht = allTokens[checkInd];

            if (rht.HitBit.GetReactionFor(pc.AssignedCharacter) == null)
            {
                rht.Select();
                currHitInd = checkInd;
                return;
            }

            checkInd = (checkInd + 1) % count;

        } while (checkInd != startInd);
    }

    private IHitBit FindFirstThreateningHitBit(Hero hero)
    {
        if (hero == null || reactionInputCards == null)
        {
            return null;
        }

        foreach (ReactionInputCard card in reactionInputCards)
        {
            foreach (ReactionHitToken token in card.reactHitTokens)
            {
                IHitBit hitBit = token.HitBit;
                if (hitBit is SingleTargetHit singleTargetHit
                    && ReferenceEquals(singleTargetHit.Target, hero))
                {
                    return hitBit;
                }

                if (hitBit is AOEHit aoeHit && aoeHit.Threatens(hero))
                {
                    return hitBit;
                }
            }
        }

        return null;
    }

    public void Select(int ind)
    {
        int upTo = 0;
        currHitInd = ind;
        foreach (ReactionInputCard reactionInputCard in reactionInputCards)
        {
            int prevUpTo = upTo;
            upTo += reactionInputCard.reactHitTokens.Count;
            if (ind < upTo && ind > -1)
            {
                int trueId = ind - prevUpTo;
                for (int i = 0; i <= trueId; i++)
                {
                    if (i == trueId)
                    {
                        reactionInputCard.reactHitTokens[i].Select();
                    }
                    else
                    {
                        reactionInputCard.reactHitTokens[i].Deselect();
                    }
                }
                break;
            }
            else
            {
                reactionInputCard.DeselectAll();
            }
        }
    }

    public void Select(IHitBit bit)
    {
        if (bit == null) return;
        int id = 0;
        foreach (ReactionInputCard ric in reactionInputCards)
        {
            foreach (ReactionHitToken rht in ric.reactHitTokens)
            {
                if (ReferenceEquals(rht.HitBit, bit))
                {
                    rht.Select();
                    currHitInd = id;
                }
                else
                {
                    rht.Deselect();
                }
                id++;
            }
        }
    }

    private IEnumerator ReactionIntializationCoroutine(List<SimpleAction> turn)
    {
        thisTurnGhostStates = DuelManager.Instance.DeclaredACtionGhostStates.ToList();
        //lockInButton.gameObject.SetActive(true);

        CanvasGroup reactorGroup = ReactorHalf.GetComponent<CanvasGroup>();
        CanvasGroup attackGroup = AttackerHalf.GetComponent<CanvasGroup>();
        CanvasGroup lockInGroup = lockInButton.GetComponent<CanvasGroup>();
        reactorGroup.alpha = 0f;
        attackGroup.alpha = 0f;
        lockInGroup.alpha = 0f;

        Vector3 attackerEnd = AttackerHalf.anchoredPosition;
        Vector3 reactorEnd = ReactorHalf.anchoredPosition;

        float pullApartDistance = 300f;
        AttackerHalf.anchoredPosition = attackerEnd + new Vector3(pullApartDistance, 0, 0);
        ReactorHalf.anchoredPosition = reactorEnd - new Vector3(pullApartDistance, 0, 0);

        Vector3 attackerStart = AttackerHalf.anchoredPosition;
        Vector3 reactorStart = ReactorHalf.anchoredPosition;

        float elapsed = 0f;
        float duration = 0.4f;
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float eased = slamEntranceCurve.Evaluate(t);
            float opacityEased = opacityCurve.Evaluate(t);

            ReactorHalf.anchoredPosition =
                Vector2.LerpUnclamped(reactorStart, reactorEnd, eased);

            AttackerHalf.anchoredPosition =
                Vector2.LerpUnclamped(attackerStart, attackerEnd, eased);

            reactorGroup.alpha = Mathf.Lerp(0, 1, opacityEased);
            attackGroup.alpha = Mathf.Lerp(0, 1, opacityEased);

            elapsed += Time.unscaledDeltaTime; // UI usually ignores timescale
            yield return null;
        }

        // Snap exactly to final
        AttackerHalf.anchoredPosition = attackerEnd;
        ReactorHalf.anchoredPosition = reactorEnd;

        reactionInputCards = new List<ReactionInputCard>();
        int i = 0;
        foreach (SimpleAction action in turn)
        {
            bool needToReact = false;
            GhostState before = thisTurnGhostStates[i];
            GhostState after = thisTurnGhostStates[i + 1];
            foreach (IActionBit b in action.Bits)
            {
                if (b is AOEHit) {needToReact = true; break;}
                if (b is SingleTargetHit st) {needToReact = st.Target == (ITargetable) pc.AssignedCharacter; break; }
            }
            if (action.IsAttack && needToReact)
            {  
                
            }

            GameObject g = Instantiate(reactionCardPrefab, container);
            ReactionInputCard ric = g.GetComponent<ReactionInputCard>();
            ric.InitializeReactionInput(action, pc, this,  before, after, buttonGroup);
            reactionInputCards.Add(ric);
            buttonGroup.AddButton(ric);

            StartCoroutine(FloatIn(g.GetComponent<CanvasGroup>(), g.GetComponent<RectTransform>()));
            yield return new WaitForSecondsRealtime(0.1f);
            i++;
        }

        //StartCoroutine(FloatIn(lockInButton.GetComponent<CanvasGroup>(), lockInButton.GetComponent<RectTransform>()));
        Select(0);
        buttonGroup.Select(0);

        yield return new WaitForSeconds(0.5f);

        if (pc.AssignedCharacter.IsDazed)
        {
            foreach (ReactionInputCard ric in reactionInputCards)
            {
                foreach (ReactionHitToken rht in ric.reactHitTokens)
                {
                    rht.AddTokenWithAnimation();
                    yield return new WaitForSeconds(0.25f);
                }
            }
        }

        Select(FindFirstThreateningHitBit(pc.AssignedCharacter));
        
    }

    private IEnumerator FloatIn(CanvasGroup cg, RectTransform rect)
    {
        yield return null;
        Vector2 startPos = rect.anchoredPosition;
        Vector2 offsetPos = startPos - Vector2.up * 50f;

        // Instant setup
        rect.anchoredPosition = offsetPos;
        cg.alpha = 0f;

        float elapsed = 0f;
        float duration = 0.5f;

        while (elapsed < duration)
        {
            float t = elapsed / duration;

            rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, startPos, t);
            cg.alpha = Mathf.Lerp(cg.alpha, 1f, t);

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        // Snap to final
        rect.anchoredPosition = startPos;
        cg.alpha = 1f;
    }

    void ClearChildren()
    {
        CancelAddTokenTrails();

        List<GameObject> children = new List<GameObject>();

        foreach (Transform child in container)
        {
            children.Add(child.gameObject);
        }

        foreach (GameObject child in children)
        {
            Destroy(child);
        }
        reactionInputCards = new List<ReactionInputCard>();
        buttonGroup.Clear();
    }

    private void CancelAddTokenTrails()
    {
        if (reactionInputCards == null)
        {
            return;
        }

        foreach (ReactionInputCard card in reactionInputCards)
        {
            if (card == null || card.reactHitTokens == null)
            {
                continue;
            }

            foreach (ReactionHitToken token in card.reactHitTokens)
            {
                if (token != null)
                {
                    token.CancelAddTokenTrails();
                }
            }
        }
    }
}
