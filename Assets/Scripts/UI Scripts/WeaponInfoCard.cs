using UnityEngine;
using Unity.UI;
using TMPro;

public class WeaponInfoCard : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private TextMeshProUGUI weaponName;
    [SerializeField] private TextMeshProUGUI weaponAttributes;
    [SerializeField] private TextMeshProUGUI weaponAD;
    [SerializeField] private TextMeshProUGUI weaponATK;
    private IWeapon weapon;
    public void InitializeCard(IWeapon w)
    {
        weapon = w;
        weaponName.text = weapon.WeaponInfo.WeaponName;
        weaponAD.text = w.AD + " AD";
        weaponATK.text = w.ATK + " ATK";
    }
}
