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
    [SerializeField] private ClassicButton button;
    private IWeapon weapon;
    private PlayerController playerController;
    public void InitializeCard(PlayerController pc, Hero hero, IWeapon w, int reactionID)
    {
        playerController = pc;
        weapon = w;
        Reaction reaction = w.GetReaction(reactionID);
        ReactionType.text = reaction.Name.ToUpper();
        ActionCount.text = reaction.ActionCost + "A";

        hero.OnReactionPrompt += (a) => button.SetInteractable(IsWeaponEquipped(hero));
        hero.OnCommitsReaction += (a) => button.SetInteractable(false);
        button.OnClickEvent.AddListener(() =>
        {
            Reaction selected = w.GetReaction(reactionID);
            selected.NetworkID = hero.GetReactionNetworkID(w, reactionID);
            pc.OnReactionPressed(selected);
        });
        button.SetInteractable(false);
    }

    private bool IsWeaponEquipped(Hero hero)
    {
        return hero.Hands.TryGetValue(weapon, out int equippedHands) && equippedHands > 0;
    }

    public void InitializeCard(PlayerController pc)
    {
        
    }
}
