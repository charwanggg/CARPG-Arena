using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;


public class ParryReaction : Reaction
{
    public override ReactionPayload? ToPayload() => BuildPayload(Array.Empty<byte>());
    protected IWeapon weapon;    
    public IWeapon Weapon => weapon;
    public override GameObject Token => GeneralInfoManager.Instance.GetToken("Parry");
    public ParryReaction(Actor p, IWeapon w)
    {
        Reactor = p;
        weapon = w;

        Name = "Parry";
        ResolutionInfo = "parry";
        ActionCost = 0;
        FlatReduction = weapon.WeaponInfo.parryRed;
        if (Reactor is Hero hero)
        {
            FlatReduction += hero.RES;
        }
        ReactionType = FocusType.Parry;

    }

    public override List<IHitBit> GetListOfAffectedBits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
    {
        return new IHitBit[] { currHB }.ToList();
    }

    public override IEnumerator ReactionResolveCoroutine
    {
        get
        {
            Reactor.HandleOnParry();
            
            Reactor.CharAnimator.PlayAnimByName("Parry");
            Actor attacker = AffectedHitBits[0].ActionUser;
            Reactor.VFXController.PlayParryVFX(attacker);
            
            //Reactor.FaceTransform(AffectedHitBits[0].ActionUser.ObjectTransform);
            DuelManager.Instance.TimePulse(0.05f, 0.15f, 0.15f);
            DuelManager.Instance.CharacterSpecialStatus(Reactor, "Parry");

            bool case1 = DuelManager.Instance.IsNextUp(Reactor);
            if (case1)
            {
                Reactor.ChangeActionCount(1);
            }
            else
            {
                DuelManager.Instance.Rally(Reactor);
            }
            
            yield return new WaitForSeconds(0.2f); 

            if (!case1)
            {
                DuelManager.Instance.CharacterSpecialStatus(Reactor, "Rally");
            }
        }
    }
    public bool isInputComplete => true;
}
