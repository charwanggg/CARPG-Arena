using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public abstract class Reaction
{
    public string Name { get; protected set;}
    public string ResolutionInfo { get; protected set; }
    public IActor Reactor { get; protected set;}
    public int ActionCost { get; protected set; }
    public int STMCost { get; protected set; } = 0;
    public float TrueMultiplier { get; protected set; } = 1f;
    public float BonusNegation { get; protected set; } = 0f;
    public int FlatReduction { get; protected set; } = 0;
    public FocusType ReactionType { get; protected set; }
    public abstract GameObject Token { get; }
    public List<IHitBit> AffectedHitBits = new List<IHitBit>();
    public abstract List<IHitBit> GetListOfAffectedBits(IHitBit currHB, List<IAction> actions, List<IHitBit> bits);
    public virtual void ApplyReactionToHits(IHitBit currHB, List<IAction> actions, List<IHitBit> bits)
    {
        currHB.SetReaction(this);
        AffectedHitBits.Add(currHB);
        Debug.Log("Affected HitBit Count after adding " + AffectedHitBits.Count);
    }
    public void CancelReaction()
    {
        Debug.Log("Cancel Reaction called " + AffectedHitBits.Count);
        foreach (IHitBit hb in AffectedHitBits)
        {
            hb.RemoveReaction(Reactor);
            Debug.Log("Removing reaction " + Name + " from hitbit");
        }
    }
    public abstract IEnumerator ReactionResolveCoroutine { get; }
}
