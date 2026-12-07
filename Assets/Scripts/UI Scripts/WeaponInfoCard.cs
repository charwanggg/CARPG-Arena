using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class WeaponInfoCard : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private TextMeshProUGUI weaponName;
    [SerializeField] private Image weaponIcon;
    [SerializeField] private TextMeshProUGUI weaponAD;
    [SerializeField] private TextMeshProUGUI weaponATK;
    private IWeapon weapon;
    public void InitializeCard(IWeapon w)
    {
        weapon = w;
        weaponIcon.sprite = w.WeaponInfo.sprite;
        weaponIcon.color = w.WeaponInfo.spriteColor;
        weaponName.text = weapon.WeaponInfo.DisplayName;
        weaponAD.text = w.AD + " AD";
        weaponATK.text = w.ATK + " ATK";
    }

    public void InitializeCard(WeaponData w)
    {
        weaponIcon.sprite = w.sprite;
        weaponIcon.color = w.spriteColor;
        weaponName.text = w.DisplayName;
        if (weaponAD != null) weaponAD.text = "";
        if (weaponATK != null) weaponATK.text = "";
    }
}
