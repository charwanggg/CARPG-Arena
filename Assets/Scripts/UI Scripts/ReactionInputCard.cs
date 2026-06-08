using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public class ReactionInputCard : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private Transform attackContainer;
    [SerializeField] private Transform reactContainer;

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
            if (bit is IHitBit hb)
            {
                ReactionHitToken rht = Instantiate(emptyReactSquare, reactContainer);
                
                if (bit is AOEHit aoe && !aoe.Threatens(pc.AssignedCharacter))
                {
                    rht.isPhantom = true;
                }

                reactHitTokens.Add(rht);
                rht.Initialize(p, hb, rc);

                int ind = i;
                hb.OnReactionAdded += (a) => UpdateReactionInputBox(ind, a);
                hb.OnReactionRemoved += (a) => ClearReactionInputBox(ind, a);
                i++;
            }
        }
        Instantiate(action.Token, attackContainer);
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
