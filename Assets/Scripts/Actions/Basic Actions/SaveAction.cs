using UnityEngine;

using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class SaveAction : SimpleAction, EndsTurn
{
    public override IChoiceCodec ChoiceCodec => NoChoiceCodec.Instance;
    public override ActionPayload? ToPayload()
    {
        if (ActionUser?.DuelID == null) return null;
        return new ActionPayload
        {
            actorDuelID = ActionUser.DuelID.Value,
            sourceIndex = -1,
            actionIndex = 5,
            data = System.Array.Empty<byte>()
        };
    }

    public override string ActionName => "Save";
    public override string Description { get; }
    public override ResourceCost BaseCost => new ResourceCost(ac: 0, stm: 0);
    public override int TargetRange => 0;
    public override bool IsAttack => false;
    public override Actor ActionUser { get; }
    public override GameObject Token => GeneralInfoManager.Instance.GetToken("Move");

    public SaveAction(Actor a)
    {
        ActionUser = a;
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
        return new SaveAction(ActionUser);
    }

    public override bool isInputComplete => true;

    public override IInputHandler GetInputHandler()
    {
        return new ConfirmInput(this);
    }

    public void HandleInput(PlayerController pc)
    {
    }
    public override IEnumerator ResolveCoroutine
    {
        get
        {
            yield return new WaitForSeconds(0.25f);
            // int poiseheal = 0;
            // poiseheal += ActionUser.RES + ((Hero)ActionUser).ActionCount * 5;
            // ActionUser.RestorePoise(poiseheal);

            ActionUser.SaveActionCount();
            DuelManager.Instance.ExhaustPlayer(ActionUser);
            yield return new WaitForSeconds(0.25f);
        }
    }
}


