using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class BlockReaction : IReaction
{
    private Hero reactor;
    private float _neg;
    public string Name => "Block";
    public float DMGmult => 1 - _neg;
    public int ActionCost => 1;
    public string ResolutionInfo => "Blocked!";
    public GameObject Token => TokenManager.Instance.BlockToken;
    public BlockReaction(Hero p, IWeapon w)
    {
        reactor = p;
        _neg = w.BlockNegation + reactor.DMGnegation;
    }

    public void ActivateReaction(HitBit currHB, List<IAction> actions, List<HitBit> bits)
    {
        int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
        if (reactor != null && reactor.BlockFocus >= focusCost)
        {
            //reactor.BlockFocus = Mathf.Max(0, reactor.BlockFocus - focusCost);
            currHB.SetReaction(this);
        }
        else
        {
            // insufficient focus -> cannot set reaction
            // leaving the HitBit's reaction null will result in a normal hit
        }
    }
    
    public IEnumerator ReactionResolveCoroutine
    {
        get
        {
            //reactor.OnBlock?.Invoke();
            //PLAY VFX
            yield return null;
        }
    }

}