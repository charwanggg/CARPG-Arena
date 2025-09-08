using UnityEngine;
using Unity.UI;
using TMPro;
using System;
using UnityEngine.UI;
using System.Linq;

public class BasicAttackCard : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI BasicAttack;
    [SerializeField] private TextMeshProUGUI ActionCount;
    [SerializeField] private TextMeshProUGUI damage;
    [SerializeField] private Button button;
    private IWeapon weapon;
    private PlayerController playerController;
    public void InitializeCard(PlayerController pc, IWeapon w, int weaponID)
    {
        playerController = pc;
        weapon = w;
        BasicAttack.text = "Basic Attack";
        ActionCount.text = w.WeaponInfo.baActionCount + "A";
        damage.text = w.AD + "";

        int abilityID = 10 * weaponID;

        button.onClick.AddListener(() => playerController.OnAbilityPressed(abilityID));
    }
}
