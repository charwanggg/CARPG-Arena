using UnityEngine;
using TMPro;
using System;
using UnityEngine.UI;
using System.Linq;

public class BasicAttackCard : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI BasicAttack;
    [SerializeField] private TextMeshProUGUI ActionCount;
    [SerializeField] private TextMeshProUGUI damage;
    [SerializeField] private UnderlineButton underlineButton;
    private IWeapon weapon;
    private PlayerController playerController;
    public void InitializeCard(PlayerController pc, IWeapon w, int weaponID)
    {
        playerController = pc;
        weapon = w;
        BasicAttack.text = "ATTACK";
        ActionCount.text = w.WeaponInfo.baActionCount + "A";
        damage.text = w.AD + "";

        int abilityID = 10 * weaponID;

        underlineButton.OnClickEvent.AddListener(() => playerController.OnAbilityPressed(abilityID));
    }
}
