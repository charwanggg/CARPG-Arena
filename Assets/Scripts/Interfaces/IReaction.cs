using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public interface IReaction
{
    string Name { get; }
    string ResolutionInfo { get; }
    int ActionCost { get; }
    float DMGmult { get; }
    float BonusNegation { get; }
    FocusType ReactionType { get; }
    GameObject Token { get; }
    Hero Reactor {get; }
    bool ActivateReaction(IHitBit currHB, List<IAction> actions, List<IHitBit> bits);
    IEnumerator ReactionResolveCoroutine { get; }
}
