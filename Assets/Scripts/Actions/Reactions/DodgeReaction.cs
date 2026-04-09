using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class DodgeReaction : IReaction, IHandlesInput, Movement
{
    public Hero Reactor {get; private set; }
    public string Name => "Dodge";
    public string ResolutionInfo => "Dodge";
    public float DMGmult => 0;
    public float BonusNegation => 0f;
    public int ActionCost => 3;
    public FocusType ReactionType => FocusType.Dodge;
    public GameObject Token => TokenManager.Instance.DodgeToken;
    private MoveAction dodgeMove;
    public int spacesLeft => dodgeMove.spacesLeft;
    public Vector2Int Destination => dodgeMove.Destination;
    public List<Vector2Int> path => dodgeMove.path;
    private bool moveQueued;
    public DodgeReaction(Hero p)
    {
        Reactor = p;
        dodgeMove = new MoveAction(p);
        moveQueued = false;
    }

    public IEnumerator ReactionResolveCoroutine
    {
        get
        {
            Reactor.HandleOnDodge();
            int r = UnityEngine.Random.Range(0, 1);
            if (r == 0)
                Reactor.CharAnimator.Animator.SetTrigger("DodgeL");
            else
                Reactor.CharAnimator.Animator.SetTrigger("DodgeR");
            if (!moveQueued) { DuelManager.Instance.InsertActionEnd(dodgeMove); moveQueued = true; }
            ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);
            yield return null;
        }
    }

    public bool ActivateReaction(IHitBit currHB, List<IAction> actions, List<IHitBit> bits)
    {
        int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
        if (Reactor != null && Reactor.DodgeFocus >= focusCost)
        {
            foreach (IHitBit hb in bits)
            {
                hb.SetReaction(this);
            }
            Reactor.ConsumeFocus(ReactionType, focusCost);
            return true;
        }
        return false;
    }
    public bool isInputComplete => true;
    public IInputHandler GetInputHandler()
    {
        return null;
    }
    public void HandleInput(PlayerController pc)
    {
        pc.HandleMovementInput(dodgeMove);
    }
    public void InitializeInput(PlayerController pc)
    {
        
    }

    public void Reset()
    {
        
    }

}