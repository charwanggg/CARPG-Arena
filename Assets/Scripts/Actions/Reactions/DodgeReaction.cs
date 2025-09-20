using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using System.Collections;
using System.Collections.Generic;


public class DodgeReaction : IReaction, IHandlesInput
{
    private Hero reactor;
    public float DMGmult => 0;
    public int ActionCost => 3;
    public string ResolutionInfo => "Dodged!";
    public GameObject Token => TokenManager.Instance.DodgeToken;
    private MoveAction dodgeMove;
    public DodgeReaction(Hero p)
    {
        reactor = p;
        //dodgeMove = new MoveAction(something something);
    }

    public IEnumerator ReactionResolveCoroutine
    {
        get
        {
            //PLAY VFX
            yield return null;
        }
    }
    public bool isInputComplete => true;
    public void HandleInput(PlayerController pc)
    {
        pc.HandleMovementInput(dodgeMove);
    }


}