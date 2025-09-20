using UnityEngine;
using Unity.UI;
using TMPro;
using System;
using UnityEngine.UI;
using System.Linq;
using System.Reflection;

public class ReactionCard : MonoBehaviour
{
    [SerializeField] private string name;
    [SerializeField] private int ReactionID;
    [SerializeField] private TextMeshProUGUI ReactionType;
    [SerializeField] private TextMeshProUGUI negation;
    [SerializeField] private TextMeshProUGUI ActionCount;
    [SerializeField] private Button button;
    private IWeapon weapon;
    private PlayerController playerController;
    public void InitializeCard(PlayerController pc, IWeapon w, string neg, int actionCount)
    {
        playerController = pc;
        weapon = w;
        ReactionType.text = name;
        ActionCount.text = actionCount + "A";
        negation.text = neg;

        button.onClick.AddListener(() => playerController.OnAbilityPressed(ReactionID));
    }
}
