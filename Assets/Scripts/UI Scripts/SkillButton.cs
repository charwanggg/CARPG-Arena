using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class SkillButton : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI skillName;
    [SerializeField] private TextMeshProUGUI actionCountAndStamina;
    [SerializeField] private SelectableButton button;
    [SerializeField] private ClassicButton reactButton;
    public bool IsActionCard => isAction;
    private bool isAction;
    public SimpleAction SkillAction => skillAction;
    private SimpleAction skillAction;
    public Reaction SkillReaction => skillReaction;
    private Reaction skillReaction;
    private PlayerController playerController;
    public PlayerCanvas playerCanvas => playerController.PlayerCanvas;
    private int ID;
    public void InitializeCard(PlayerController pc, Hero hero, IWeapon w, int id)
    {
        playerController = pc;
        ID = id;
        skillAction = w.GetAction(id);
        skillName.text = skillAction.ActionName.ToUpper();
        actionCountAndStamina.text = $"<sprite name=\"actionenergy\"> {skillAction.Cost.ActionCount}\n<sprite name=\"stamina\"> {skillAction.Cost.Stamina}";

        hero.OnTurnPrompt += () => button.SetInteractable(true);
        hero.OnDeclareTurn += (a) => button.SetInteractable(false);
        button.OnSelectEvent.AddListener(() =>
        {
            playerController.OnAbilityPressed(skillAction);
        });
        isAction = true;
        button.SetInteractable(false);
    }

    public void InitializeCardForReactions(PlayerController pc, Hero hero, IWeapon weapon, int id)
    {
        playerController = pc;
        ID = id;
        skillReaction = weapon.GetReaction(id);
        skillName.text = skillReaction.Name;
        actionCountAndStamina.text = skillReaction.ActionCost + "<sprite name=\"actionenergy\">";

        button.enabled = false;
        reactButton.enabled = true;

        hero.OnReactionPrompt += (a) =>
        {
            bool isWeaponEquipped = hero.Hands.TryGetValue(weapon, out int equippedHands)
                && equippedHands > 0;
            reactButton.SetInteractable(isWeaponEquipped);
        };
        hero.OnCommitsReaction += (a) => reactButton.SetInteractable(false);
        
        reactButton.OnClickEvent.AddListener(() =>
        {
            playerController.OnReactionPressed(weapon.GetReaction(id));
        });
        isAction = false;
        reactButton.SetInteractable(false);
    }


}
