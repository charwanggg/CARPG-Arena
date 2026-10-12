using UnityEngine;
using TMPro;
using System;
using UnityEngine.UI;
using System.Linq;
using System.Reflection;

public class ReactionButton : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI ReactionType;
    [SerializeField] private TextMeshProUGUI negation;
    [SerializeField] private TextMeshProUGUI ActionCount;
    [SerializeField] private UnderlineButton button;
    private IWeapon weapon;
    private PlayerController playerController;
    public void InitializeCard(PlayerController pc, IWeapon w, int reactionID)
    {
        playerController = pc;
        weapon = w;
        Reaction reaction = w.GetReaction(reactionID);
        ReactionType.text = reaction.Name.ToUpper();
        ActionCount.text = reaction.ActionCost + "A";

        pc.AssignedCharacter.OnReactionPrompt += (a) => button.SetInteractable(true);
        pc.AssignedCharacter.OnDeclareReaction += (a) => button.SetInteractable(false);
        button.OnClickEvent.AddListener(() =>
        {
            Reaction selected = w.GetReaction(reactionID);
            selected.NetworkID = pc.AssignedCharacter.GetReactionNetworkID(w, reactionID);
            pc.OnReactionPressed(selected);
        });
        button.SetInteractable(false);
    }

    public void InitializeCard(PlayerController pc)
    {
        
    }
}
