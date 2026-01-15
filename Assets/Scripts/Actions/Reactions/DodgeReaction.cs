using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class DodgeReaction : IReaction, IHandlesInput, Movement
{
    private Hero reactor;
    public string Name => "Dodge";
    public float DMGmult => 0;
    public int ActionCost => 3;
    public string ResolutionInfo => "Dodge!";
    public GameObject Token => TokenManager.Instance.DodgeToken;
    private MoveAction dodgeMove;
    public int spacesLeft => dodgeMove.spacesLeft;
    public Vector2Int Destination => dodgeMove.Destination;
    public List<Vector2Int> path => dodgeMove.path;
    private bool moveQueued;
    private int focusCost;
    public DodgeReaction(Hero p)
    {
        reactor = p;
        dodgeMove = new MoveAction(p);
        moveQueued = false;
    }

    public IEnumerator ReactionResolveCoroutine
    {
        get
        {
            reactor.HandleOnDodge();
            int r = UnityEngine.Random.Range(0, 1);
            if (r == 0)
                reactor.CharAnimator.animator.SetTrigger("DodgeL");
            else
                reactor.CharAnimator.animator.SetTrigger("DodgeR");
            if (!moveQueued) { DuelManager.Instance.InsertActionEnd(dodgeMove); moveQueued = true; }
            ReactionBangManager.Instance.CreateReactionBang(reactor.ObjectTransform.position, this);
            yield return null;
        }
    }

    public void ActivateReaction(HitBit currHB, List<IAction> actions, List<HitBit> bits)
    {
        int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
        if (reactor != null && reactor.DodgeFocus >= focusCost)
        {
            // reactor.DodgeFocus -= focusCost;
            // reactor.ConsumeReaction(); // Clear Dazed after declaring reaction
            foreach (HitBit hb in bits)
            {
                hb.SetReaction(this);
            }
            reactor.ConsumeFocus(FocusType.Dodge, focusCost);
        }
        else
        {
            // insufficient focus -> cannot set dodge reaction
        }
    }
    public bool isInputComplete => true;
    public void HandleInput(PlayerController pc)
    {
        pc.HandleMovementInput(dodgeMove);
    }

}