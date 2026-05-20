using UnityEngine;

using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class SaveAction : IAction, EndsTurn
{
    public string Name => "Save";
    public string Description { get; private set; }
    public int ActionCost => 0;
    public int STMCost => 0;
    public int TargetRange => 0;
    public bool IsAttack => false;
    public ICharacter Actor { get; private set; }
    public GameObject Token => TokenManager.Instance.MoveToken;

    public SaveAction(ICharacter a)
    {
        Actor = a;
    }

    public List<IActionBit> Bits
    {
        get
        {
            List<IActionBit> ret = new List<IActionBit>();
            return ret;
        }
    }

    public IAction Copy()
    {
        return new SaveAction(Actor);
    }

    public bool isInputComplete => true;

    public IInputHandler GetInputHandler()
    {
        return new ConfirmInput();
    }

    public void HandleInput(PlayerController pc)
    {
    }
    public void InitializeInput(PlayerController pc)
    {
        
    }

    public IEnumerator ResolveCoroutine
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
            DuelManager.Instance.PlayerEndsRound(Actor);
        }
    }
}
