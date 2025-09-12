using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using System.Collections;
using System.Collections.Generic;


public class DodgeReaction : IReaction
{
    private Hero reactor;
    public float DMGmult => 0;
    public int ActionCost => 3;
    public string ResolutionInfo => "Dodged!";
    public GameObject Token => TokenManager.Instance.DodgeToken;
    public DodgeReaction(Hero p)
    {
        reactor = p;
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