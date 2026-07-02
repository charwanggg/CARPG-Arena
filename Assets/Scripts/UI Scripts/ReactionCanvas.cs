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
    [SerializeField] private Transform container;
    [SerializeField] private GameObject reactionCard;
    [SerializeField] private Image AttackerIcon;
    [SerializeField] private Image ReactorIcon;
    [SerializeField] private PlayerController pc;
    [SerializeField] private AnimationCurve slamEntranceCurve;
    [SerializeField] private AnimationCurve opacityCurve;
    [SerializeField] private RectTransform ReactorHalf;
    [SerializeField] private RectTransform AttackerHalf;
    [SerializeField] private GameObject lockInButton;
    [SerializeField] private SelectableButtonGroup buttonGroup;
    private List<SimpleAction> currTurn;
    private List<ReactionInputCard> reactionInputCards;
    private int currHitInd;
    private List<GhostState> thisTurnGhostStates;
    void Awake()
    {
        this.gameObject.SetActive(false);
    }

    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        // if (Input.GetKeyUp(KeyCode.K))
        // {
        //     InitiailzeReactionCanvas(currTurn);
        // }
    }


    public void InitiailzeReactionCanvas(List<SimpleAction> turn)
    {
        currTurn = turn;
        ClearChildren();
        ReactorIcon.sprite = pc.AssignedCharacter.Icon; 
        AttackerIcon.sprite = turn.ElementAt(0).ActionUser.Icon;
        ReactorHalf.gameObject.SetActive(false);
        AttackerHalf.gameObject.SetActive(false);
        lockInButton.gameObject.SetActive(false);
        StartCoroutine(ReactionIntializationCoroutine(turn));
    }

    public void SelectNext()
    {
        Select(currHitInd + 1);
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

        ReactorHalf.gameObject.SetActive(true);
        AttackerHalf.gameObject.SetActive(true);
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

            GameObject g = Instantiate(reactionCard, container);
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
}
