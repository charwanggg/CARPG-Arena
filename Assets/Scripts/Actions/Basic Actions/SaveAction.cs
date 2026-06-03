using UnityEngine;

using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class SaveAction : SimpleAction, EndsTurn
{
    public override string Name => "Save";
    public override string Description { get; }
    public override int ActionCost => 0;
    public override int STMCost => 0;
    public override int TargetRange => 0;
    public override bool IsAttack => false;
    public override IActor Actor { get; }
    public override GameObject Token => TokenManager.Instance.MoveToken;

    public SaveAction(IActor a)
    {
        Actor = a;
    }

    public override List<IActionBit> Bits
    {
        get
        {
            List<IActionBit> ret = new List<IActionBit>();
            return ret;
        }
    }

    public override SimpleAction Copy()
    {
        return new SaveAction(Actor);
    }

    public override bool isInputComplete => true;

    public override IInputHandler GetInputHandler()
    {
        return new ConfirmInput(this);
    }

    public void HandleInput(PlayerController pc)
    {
    }
    public override void InitializeInput(PlayerController pc)
    {
        
    }

    public override IEnumerator ResolveCoroutine
    {
        get
        {
            yield return new WaitForSeconds(0.25f);
            int poiseheal = 0;
            if (Actor is Hero)
            {
                poiseheal += ((Hero)Actor).RES + ((Hero)Actor).ActionCount * 5;
            }
            Actor.SaveActionCount();
            Actor.RestorePoise(poiseheal);
            DuelManager.Instance.ExhaustPlayer(Actor);
        }
    }
}

