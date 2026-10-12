using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class SkillButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TextMeshProUGUI skillName;
    [SerializeField] private TextMeshProUGUI actionCountAndStamina;
    [SerializeField] private UnderlineSelectButton button;
    [SerializeField] private UnderlineButton reactButton;
    public bool IsActionCard => isAction;
    private bool isAction;
    public SimpleAction SkillAction => skillAction;
    private SimpleAction skillAction;
    public Reaction SkillReaction => skillReaction;
    private Reaction skillReaction;
    private PlayerController playerController;
    public PlayerCanvas playerCanvas => playerController.PlayerCanvas;
    private int ID;
    public void InitializeCard(PlayerController pc, IWeapon w, int id)
    {
        playerController = pc;
        ID = id;
        skillAction = w.GetAction(id);
        skillName.text = skillAction.Name.ToUpper();
        actionCountAndStamina.text = skillAction.ActionCost + "A "
            + skillAction.STMCost + "STM";

        pc.AssignedCharacter.OnTurnPrompt += () => button.SetInteractable(true);
        pc.AssignedCharacter.OnDeclareTurn += (a) => button.SetInteractable(false);
        button.OnSelectEvent.AddListener(() =>
        {
            usedThisHover = true;
            //playerController.ghost.STM += skillAction.STMCost;
            playerController.OnAbilityPressed(skillAction);
        });
        button.OnDoubleClickEvent.AddListener(QueueSelfCastOnDoubleClick);
        isAction = true;
        button.SetInteractable(false);
    }

    public void InitializeCardForReactions(PlayerController pc, IWeapon weapon, int id)
    {
        playerController = pc;
        ID = id;
        skillReaction = weapon.GetReaction(id);
        skillName.text = skillReaction.Name;
        actionCountAndStamina.text = skillReaction.ActionCost + "A ";

        button.enabled = false;
        reactButton.enabled = true;

        pc.AssignedCharacter.OnReactionPrompt += (a) => reactButton.SetInteractable(true);
        pc.AssignedCharacter.OnDeclareReaction += (a) => reactButton.SetInteractable(false);
        
        reactButton.OnClickEvent.AddListener(() =>
        {
            usedThisHover = true;
            Reaction selected = weapon.GetReaction(id);
            selected.NetworkID = playerController.AssignedCharacter.GetReactionNetworkID(weapon, id);
            playerController.OnReactionPressed(selected);
        });
        isAction = false;
        reactButton.SetInteractable(false);
    }

    private bool usedThisHover;

    public bool CanQueueOnDoubleClick()
    {
        return isAction && skillAction != null && skillAction.isInputComplete
            && skillAction.GetInputHandler() is ConfirmInput;
    }

    public void QueueSelfCastOnDoubleClick()
    {
        if (!CanQueueOnDoubleClick()) return;
        playerController.AddAction(skillAction.Copy());
        playerController.HandleFinishAction();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isAction)
        {
            usedThisHover = false;
            //playerController.ghost.STM -= skillAction.STMCost;
        }
            
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isAction)
        {
            //playerController.ghost.STM += skillAction.STMCost;
        }
    }

}
