using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class DodgeReaction : Reaction, IHandlesInput, Movement
{
    public override GameObject Token => TokenManager.Instance.DodgeToken;
    private MoveAction dodgeMove;
    public int spacesLeft => dodgeMove.spacesLeft;
    public Vector2Int Destination => dodgeMove.Destination;
    public List<Vector2Int> path => dodgeMove.path;
    private bool moveQueued;
    public DodgeReaction(Hero p)
    {
        Name = "Dodge";
        ResolutionInfo = "dodge";
        ActionCost = 3;
        TrueMultiplier = 0f;
        ReactionType = FocusType.Dodge;
        Reactor = p;
        
        dodgeMove = new MoveAction(p);
        moveQueued = false;
    }

    public override IEnumerator ReactionResolveCoroutine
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
    public override List<IHitBit> GetListOfAffectedBits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
    {
        int startIndex = bits.IndexOf(currHB);
        if (startIndex == -1) return new List<IHitBit>();
        List<IHitBit> affected = bits.GetRange(startIndex, bits.Count - startIndex);
        return affected;
    }
    public override void ApplyReactionToHits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
    {
        AffectedHitBits = GetListOfAffectedBits(currHB, actions, bits);
        foreach (IHitBit hb in AffectedHitBits)
        {
            hb.SetReaction(this);
        }
    }
    public bool isInputComplete => true;
    public IInputHandler GetInputHandler()
    {
        return new DodgeMoveInput(dodgeMove);
    }
}

public class DodgeMoveInput : MovementInput
{
    public DodgeMoveInput(Movement m) : base (m)
    {
    }

    public override void SetController(PlayerController c)
    {
        pc = c;
        
        dotIndicator = (DotIndicator) pc.im.GetIndicatorOfType("Dot", IndicatorType.Dot);
        pathIndicator = (ArrowIndicator) pc.im.GetIndicatorOfType("Line", IndicatorType.Arrow);
        dotIndicator.Show();  
        pathIndicator.Show();
       
        pathIndicator.SetMovement(movementaction);
    }
    public override void OnMouseUp(Vector2 pos)
    {   
        leftClick = false;
        Space s = pc.RaycastSpace(pos); 
        if (s == null) return;
        if (s.boardPosition == downedPos && movementaction.path.Count > 1 && s.boardPosition == confirmDestination)
        {
            pc.AssignedCharacter.ghost.MoveTo(s.boardPosition);
            pc.HandleFinishAction(); 
            return;
        } 
        else
        {
            if (!(s.onThisSpace is Terrain))
            {
                Vector2Int a = ((MovementAim)movementaction).PathTo(s.boardPosition);
                pathIndicator.SetMovement(movementaction);
            }
            
        }
        currSpace = null;
    }
}


public class StaleDodgeReaction : Reaction
{
    public override GameObject Token => TokenManager.Instance.DodgeToken;
    public StaleDodgeReaction(Hero p)
    {
        Name = "Dodge";
        ResolutionInfo = "dodge";
        ActionCost = 3;
        STMCost = 15;
        TrueMultiplier = 0f;
        
        FocusCost = 0;
        ReactionType = FocusType.Dodge;
        Reactor = p;
    }

    public override IEnumerator ReactionResolveCoroutine
    {
        get
        {
            Reactor.HandleOnDodge();
            int r = UnityEngine.Random.Range(0, 1);
            if (r == 0)
                Reactor.CharAnimator.Animator.SetTrigger("DodgeL");
            else
                Reactor.CharAnimator.Animator.SetTrigger("DodgeR");
            ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);
            yield return null;
        }
    }
    public override List<IHitBit> GetListOfAffectedBits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
    {
        foreach (SimpleAction action in actions)
        {
            if (!action.Bits.Contains(currHB)) continue;

            List<IHitBit> affected = new List<IHitBit>();
            foreach (IActionBit bit in action.Bits)
            {
                if (bit is IHitBit hb)
                {
                    affected.Add(hb);
                }
            }
            return affected;
        }

        return new List<IHitBit>();
    }
    public override void ApplyReactionToHits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
    {
        AffectedHitBits = GetListOfAffectedBits(currHB, actions, bits);
        foreach (IHitBit hb in AffectedHitBits)
        {
            hb.SetReaction(this);
        }
    }
}
