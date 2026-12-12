using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ReloadAction : WeaponAction, InstantResolution
{
    internal const int NetworkActionIndex = -1;
    public const int ActionCountCost = 2;

    public override IChoiceCodec ChoiceCodec => NoChoiceCodec.Instance;
    public override ActionPayload? ToPayload() => BuildWeaponPayload(NetworkActionIndex);

    public static bool IsMagazineEmpty(IWeapon weapon, Ghost ghost, bool usePlanningAmmo = false)
    {
        if (weapon.WeaponInfo.magazineSize <= 0) return false;

        int ammo = (usePlanningAmmo || ghost.IsPlanning) && ghost.TryGetAmmo(weapon, out int plannedAmmo)
            ? plannedAmmo
            : weapon.CurrentAmmo;
        return ammo == 0;
    }

    public ReloadAction(IWeapon weapon)
    {
        Weapon = weapon;
        Owner = weapon.Owner;
    }

    public override string ActionName => "Reload";
    public override string Description => "Refill the weapon's magazine.";
    public override ResourceCost BaseCost => new ResourceCost(ac: ActionCountCost);
    public override bool IsAttack => false;
    public override int TargetRange => 0;
    public override GameObject Token => GeneralInfoManager.Instance.GetToken("Reload");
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
