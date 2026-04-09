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
    [SerializeField] private UnderlineSelectButton underlineButton;
    private IWeapon weapon;
    private PlayerController playerController;
    public void InitializeCard(PlayerController pc, IWeapon w, WeaponCard wc)
    {
        playerController = pc;
        weapon = w;
        BasicAttack.text = "ATTACK";
        ActionCount.text = w.WeaponInfo.baActionCount + "A";
        damage.text = w.AD + "";

        //int abilityID = 10 * weaponID;
        IAction a = w.GetAction(0);
        underlineButton.OnClickEvent.AddListener(() => {
            playerController.OnAbilityPressed(a);
            wc.SetActiveButton(this.underlineButton);
            });
    }
}
