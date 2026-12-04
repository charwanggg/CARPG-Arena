using UnityEngine;
using UnityEngine.UI;

public class AmmoTracker : MonoBehaviour
{
    [SerializeField] private Image[] ammoIcons;
    [SerializeField] private Color highlightColor;
    [SerializeField] private Color availableColor;
    [SerializeField] private Color emptyColor;
    private IWeapon trackedWeapon;
    private Ghost ghost;

    public void Initialize(IWeapon weapon, PlayerController pc)
        => Initialize(weapon, pc.AssignedCharacter.ghost);

    public void Initialize(IWeapon weapon, Ghost planningGhost)
    {
        Unsubscribe();
        trackedWeapon = weapon;
        ghost = planningGhost;
        ghost.OnWeaponAmmoChanged += OnGhostAmmoChanged;
        trackedWeapon.OnAmmoChanged += UpdateAmmoTracker;
        UpdateAmmoTracker();
    }

    private void OnGhostAmmoChanged(IWeapon weapon)
    {
        if (weapon == trackedWeapon) UpdateAmmoTracker();
    }

    private void OnDestroy() => Unsubscribe();

    private void Unsubscribe()
    {
        if (ghost != null) ghost.OnWeaponAmmoChanged -= OnGhostAmmoChanged;
        if (trackedWeapon != null) trackedWeapon.OnAmmoChanged -= UpdateAmmoTracker;
    }

    private void UpdateAmmoTracker()
    {
        bool planning = ghost.IsPlanning;
        int rounds = planning && ghost.TryGetAmmo(trackedWeapon, out int ghostAmmo)
            ? ghostAmmo
            : trackedWeapon.CurrentAmmo;
        int maxAmmo = trackedWeapon.WeaponInfo.magazineSize;
        Color loadedColor = planning ? highlightColor : availableColor;

        for (int i = 0; i < ammoIcons.Length; i++)
        {
            ammoIcons[i].enabled = i < maxAmmo;
            ammoIcons[i].color = i < rounds ? loadedColor : emptyColor;
        }
    }
}
