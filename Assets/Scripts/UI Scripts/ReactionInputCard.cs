using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class ReactionInputCard : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private RectContainer attackContainer;
    [SerializeField] private Transform reactContainer;
    [SerializeField] private TextMeshProUGUI text;

    [Header("Prefabs")]
    [SerializeField] private ReactionHitToken emptyReactSquare;
    private ReactionCanvas rc;
    private SimpleAction action;
    private PlayerController pc;
    public List<ReactionHitToken> reactHitTokens;
    public void InitializeReactionInput(SimpleAction a, PlayerController p, ReactionCanvas r)
    {
        action = a;
        pc = p;
        rc = r;
        int i = 0;
        reactHitTokens = new List<ReactionHitToken>();
        foreach (IActionBit bit in action.Bits)
        {
            if (bit is SingleTargetHit st)
            {
                if (ReferenceEquals(st.Target, pc.AssignedCharacter))
                {
                    ReactionHitToken rht = Instantiate(emptyReactSquare, reactContainer);
                    reactHitTokens.Add(rht);
                    rht.Initialize(p, st, rc);

                    int ind = i;
                    st.OnReactionAdded += (a) => UpdateReactionInputBox(ind, a);
                    st.OnReactionRemoved += (a) => ClearReactionInputBox(ind, a);
                    i++;
                }   
            } else if (bit is AOEHit aoe)
            {
                ReactionHitToken rht = Instantiate(emptyReactSquare, reactContainer);
                
                if (!aoe.Threatens(pc.AssignedCharacter))
                {
                    rht.isPhantom = true;
                }

                reactHitTokens.Add(rht);
                rht.Initialize(p, aoe, rc);

                int ind = i;
                aoe.OnReactionAdded += (a) => UpdateReactionInputBox(ind, a);
                aoe.OnReactionRemoved += (a) => ClearReactionInputBox(ind, a);
                i++;
            }
        }

        GameObject t = Instantiate(action.Token);
        attackContainer.Insert(t.GetComponent<RectTransform>());

        text.text = a.Name;
    }

    public void DeselectAll()
    {
        foreach (ReactionHitToken rht in reactHitTokens)
        {
            rht.Deselect();
        }
    }


    public void UpdateReactionInputBox(int ind, Reaction r)
    {
        if (ReferenceEquals(r.Reactor, pc.AssignedCharacter))
        {
            GameObject g = Instantiate(r.Token, reactHitTokens.ElementAt(ind).transform);
            g.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            reactHitTokens.ElementAt(ind).Insert(g);
        }
    }

    public void ClearReactionInputBox(int ind, Reaction r)
    {
        if (ReferenceEquals(r.Reactor, pc.AssignedCharacter))
        {
            reactHitTokens.ElementAt(ind).RemoveReactToken();
        }
    }
}
