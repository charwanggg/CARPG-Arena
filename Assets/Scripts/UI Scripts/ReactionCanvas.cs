using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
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
    private List<IAction> currTurn;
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

    public void InitiailzeReactionCanvas(List<IAction> turn)
    {
        currTurn = turn;
        ClearChildren();
        ReactorIcon.sprite = pc.AssignedCharacter.Icon; 
        AttackerIcon.sprite = turn.ElementAt(0).Actor.Icon;
        ReactorHalf.gameObject.SetActive(false);
        AttackerHalf.gameObject.SetActive(false);
        lockInButton.gameObject.SetActive(false);
        StartCoroutine(ReactionIntializationCoroutine(turn));
    }

    private IEnumerator ReactionIntializationCoroutine(List<IAction> turn)
    {

        ReactorHalf.gameObject.SetActive(true);
        AttackerHalf.gameObject.SetActive(true);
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

        bool isFirst = true;
        ReactionInputCard first;
        foreach (IAction action in turn)
        {
            bool needToReact = false;
            foreach (IActionBit b in action.Bits)
            {
                if (b is AOEHit) {needToReact = true; break;}
                if (b is SingleTargetHit st) {needToReact = st.Target == (ITargetable) pc.AssignedCharacter; break; }
            }
            if (action.IsAttack && needToReact)
            {  
                GameObject g = Instantiate(reactionCard, container);
                g.GetComponent<ReactionInputCard>().InitializeReactionInput(action, pc);
                StartCoroutine(FloatIn(g.GetComponent<CanvasGroup>(), g.GetComponent<RectTransform>()));
                if (isFirst)
                {
                    g.GetComponent<ReactionInputCard>().SetFirstActive();
                    isFirst = false;
                }
            }
            yield return new WaitForSecondsRealtime(0.1f);
        }

        StartCoroutine(FloatIn(lockInButton.GetComponent<CanvasGroup>(), lockInButton.GetComponent<RectTransform>()));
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
    }
}
