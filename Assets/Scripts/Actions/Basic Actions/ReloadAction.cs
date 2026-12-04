using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ReloadAction : WeaponAction, InstantResolution
{
    public ReloadAction(IWeapon weapon)
    {
        Weapon = weapon;
        Owner = weapon.Owner;
    }

    public override string ActionName => "Reload";
    public override string Description => "Refill the weapon's magazine.";
    public override ResourceCost BaseCost => new ResourceCost(ac: 2);
    public override bool IsAttack => false;
    public override int TargetRange => 0;
    public override GameObject Token => GeneralInfoManager.Instance.GetToken("Move");
    public override List<IActionBit> Bits { get; } = new List<IActionBit>();
    public override bool isInputComplete => true;
    public override Actor ActionUser => Owner;

    public override SimpleAction Copy() => new ReloadAction(Weapon);
    public override IInputHandler GetInputHandler() => new ConfirmInput(this);

    public override IEnumerator ResolveCoroutine
    {
        get
        {
            GameObject.Instantiate(VFXManager.Instance.GetVFXByName("Reload"), ActionUser.GetModelCenter(), Quaternion.identity);
            Weapon.Reload();
            DuelManager.Instance.CharacterSpecialStatus(ActionUser, "Reloaded");
            yield return new WaitForSeconds(1f);
        }
    }

    public void InstantResolve()
    {
        ActionUser.ghost.Reload(Weapon);
    }

    public void Undo()
    {
        // The previous ghost snapshot restores the magazine.
    }

}
