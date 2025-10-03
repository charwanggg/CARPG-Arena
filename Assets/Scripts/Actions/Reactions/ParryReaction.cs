using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using System.Collections;
using System.Collections.Generic;


public class ParryReaction : IReaction 
{
    private Hero reactor;
    private IWeapon weapon;
    private float DMGneg;
    public float DMGmult => 1 - DMGneg;
    public int ActionCost => 0;
    public string ResolutionInfo => "Parry!";
    public GameObject Token => TokenManager.Instance.ParryToken;
    private MoveAction dodgeMove;
    private bool moveQueued;
    public ParryReaction(Hero p, IWeapon w)
    {
        reactor = p;
        weapon = w;
        Debug.Log(w + " ");
        Debug.Log(w.ParryNegation + "AHH");
        DMGneg = w.ParryNegation;
        dodgeMove = new MoveAction(p);
        moveQueued = false;
    }

    public IEnumerator ReactionResolveCoroutine
    {
        get
        {
            reactor.ChangeActionCount(1);
            yield return null;
        }
    }
    public bool isInputComplete => true;
    public void HandleInput(PlayerController pc)
    {
        pc.HandleMovementInput(dodgeMove);
    }

}