using UnityEngine;
using TMPro;
using System;
using UnityEngine.UI;
using System.Linq;
using System.Reflection;

public class ReactionCard : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI ReactionType;
    [SerializeField] private TextMeshProUGUI negation;
    [SerializeField] private TextMeshProUGUI ActionCount;
    [SerializeField] private UnderlineButton button;
    private IWeapon weapon;
    private PlayerController playerController;
    public void InitializeCard(PlayerController pc, IWeapon w, string name, int reactionID, string neg, int actionCount)
    {
        playerController = pc;
        weapon = w;
        ReactionType.text = name.ToUpper();
        ActionCount.text = actionCount + "A";
        negation.text = neg;

        button.OnClickEvent.AddListener(() => playerController.OnReactionPressed(reactionID));
    }
}
