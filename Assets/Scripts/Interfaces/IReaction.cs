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
    void ActivateReaction(HitBit currHB, List<IAction> actions, List<HitBit> bits);
    IEnumerator ReactionResolveCoroutine { get; }
}
