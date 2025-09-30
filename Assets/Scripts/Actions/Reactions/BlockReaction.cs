using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using System.Collections;
using System.Collections.Generic;


public class BlockReaction : IReaction
{
    private Hero reactor;
    private float _neg;
    public float DMGmult => 1 - _neg;
    public int ActionCost => 1;
    public string ResolutionInfo => "Blocked!";
    public GameObject Token => TokenManager.Instance.BlockToken;
    public BlockReaction(Hero p)
    {
        reactor = p;
        _neg = 0.7f + reactor.DMGnegation;
        // rollReaction();
    }

    public BlockReaction(Hero p, IWeapon w)
    {
        reactor = p;
        _neg = w.BlockNegation + reactor.DMGnegation;
    }
    
    public IEnumerator ReactionResolveCoroutine
    {
        get
        {
            //PLAY VFX
            yield return null;
        }
    }

}