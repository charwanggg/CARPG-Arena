using UnityEngine;
using TMPro;
using System;
using UnityEngine.UI;
using System.Linq;

public class BasicAttackButton : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI BasicAttack;
    [SerializeField] private TextMeshProUGUI ActionCount;
    [SerializeField] private TextMeshProUGUI damage;
    [SerializeField] private UnderlineSelectButton button;
    private IWeapon weapon;
    private PlayerController playerController;
    public void InitializeCard(PlayerController pc, IWeapon w)
    {
        playerController = pc;
        weapon = w;
        BasicAttack.text = "ATTACK";
        ActionCount.text = w.WeaponInfo.baActionCount + "A";
        damage.text = w.AD + "";

        //int abilityID = 10 * weaponID;
        SimpleAction a = w.GetAction(0);
        button.OnSelectEvent.AddListener(() => {
            playerController.OnAbilityPressed(a);
        });

        pc.AssignedCharacter.OnTurnPrompt += () => button.SetInteractable(true);
        pc.AssignedCharacter.OnDeclareTurn += (a) => button.SetInteractable(false);
        button.SetInteractable(false);
    }
}
