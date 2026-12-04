using UnityEngine;
using TMPro;

public class BasicAttackButton : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI BasicAttack;
    [SerializeField] private TextMeshProUGUI ActionCount;
    [SerializeField] private SelectableButton button;
    private IWeapon weapon;
    private Hero hero;
    private PlayerController playerController;
    private SimpleAction attack;

    public void InitializeCard(PlayerController pc, Hero hero, IWeapon w)
    {
        Unsubscribe();
        playerController = pc;
        this.hero = hero;
        weapon = w;
        attack = w.GetAction(0);

        button.OnSelectEvent.AddListener(SelectAttack);
        hero.OnTurnPrompt += OnTurnPrompt;
        hero.OnDeclareTurn += OnDeclareTurn;
        hero.ghost.OnWeaponAmmoChanged += OnPlannedAmmoChanged;
        weapon.OnAmmoChanged += RefreshLabel;
        button.SetInteractable(false);
        RefreshLabel();
    }

    private void SelectAttack() => playerController.OnAbilityPressed(attack);

    private void OnTurnPrompt()
    {
        button.SetInteractable(true);
        RefreshLabel();
    }

    private void OnDeclareTurn(System.Collections.Generic.List<SimpleAction> actions)
        => button.SetInteractable(false);

    private void OnPlannedAmmoChanged(IWeapon changedWeapon)
    {
        if (ReferenceEquals(changedWeapon, weapon)) RefreshLabel();
    }

    private void RefreshLabel()
    {
        bool shouldReload = weapon.WeaponInfo.weaponType == WeaponType.Ranged &&
            ReloadAction.IsMagazineEmpty(weapon, hero.ghost);
        BasicAttack.text = shouldReload ? "RELOAD" : "ATTACK";
        int cost = shouldReload ? ReloadAction.ActionCountCost : weapon.WeaponInfo.baActionCount;
        ActionCount.text = $"<sprite name=\"actionenergy\"> {cost}";
    }

    private void OnDestroy() => Unsubscribe();

    private void Unsubscribe()
    {
        if (hero == null) return;

        button.OnSelectEvent.RemoveListener(SelectAttack);
        hero.OnTurnPrompt -= OnTurnPrompt;
        hero.OnDeclareTurn -= OnDeclareTurn;
        if (hero.ghost != null) hero.ghost.OnWeaponAmmoChanged -= OnPlannedAmmoChanged;
        weapon.OnAmmoChanged -= RefreshLabel;
    }
}
