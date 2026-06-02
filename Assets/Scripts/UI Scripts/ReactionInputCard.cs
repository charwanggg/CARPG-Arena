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
    private IAction action;
    private PlayerController pc;
    private List<ReactionHitToken> reactSquares;
    public void InitializeReactionInput(IAction a, PlayerController p)
    {
        action = a;
        pc = p;
        int i = 0;
        reactSquares = new List<ReactionHitToken>();
        foreach (IActionBit bit in action.Bits)
        {
            if (bit is IHitBit hb)
            {
                ReactionHitToken rht = Instantiate(emptyReactSquare, reactContainer);
                
                if (bit is AOEHit aoe && !aoe.Threatens(pc.AssignedCharacter))
                {
                    rht.isPhantom = true;
                }

                reactSquares.Add(rht);
                rht.Initialize(p, hb);

                int ind = i;
                hb.OnReactionAdded += (a) => UpdateReactionInputBox(ind, a);
                hb.OnReactionRemoved += (a) => ClearReactionInputBox(ind, a);
                i++;
            }
        }
        Instantiate(action.Token, attackContainer);
    }

    public void SetFirstActive()
    {
        if (reactSquares.Count > 0)
        {
            //reactSquares.ElementAt(0).OnClick();
        }
    }

    public void UpdateReactionInputBox(int ind, Reaction r)
    {
        if (ReferenceEquals(r.Reactor, pc.AssignedCharacter))
        {
            GameObject g = Instantiate(r.Token, reactSquares.ElementAt(ind).transform);
            g.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            reactSquares.ElementAt(ind).Insert(g);
        }
    }

    public void ClearReactionInputBox(int ind, Reaction r)
    {
        if (ReferenceEquals(r.Reactor, pc.AssignedCharacter))
        {
            reactSquares.ElementAt(ind).RemoveReactToken();
        }
    }
}
