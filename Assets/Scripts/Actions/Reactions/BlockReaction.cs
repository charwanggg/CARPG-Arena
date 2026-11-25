using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;


public class BlockReaction : Reaction
{
    public override GameObject Token => GeneralInfoManager.Instance.GetToken("Block");
    public override ReactionPayload? ToPayload() => BuildPayload(Array.Empty<byte>());
    public IWeapon Weapon => weapon;
    private IWeapon weapon;
    public BlockReaction(Actor p, IWeapon w)
    {
        Name = "Block";
        ResolutionInfo = "block";
        ActionCost = 1;
        BonusNegation = w.BlockNegation;
        ReactionType = FocusType.Block;

        Reactor = p;
        weapon = w;
    }

    public override List<IHitBit> GetListOfAffectedBits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
    {
        return new IHitBit[] { currHB }.ToList();
    }
    
    public override IEnumerator ReactionResolveCoroutine
    {
        get
        {
            Reactor.HandleOnBlock();
            //Reactor.CharAnimator.PlayAnimByName("Block");

            Actor attacker = AffectedHitBits[0].ActionUser;
            Reactor.FaceTransform(attacker.ObjectTransform);
            Reactor.VFXController.PlayBlockVFX(attacker);
            DuelManager.Instance.CharacterSpecialStatus(Reactor, "Block");
            yield return null;
        }
    }
}
