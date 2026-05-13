using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using NUnit.Framework;

public class SkillCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TextMeshProUGUI skillName;
    [SerializeField] private TextMeshProUGUI actionCountAndStamina;
    [SerializeField] private UnderlineSelectButton button;
    public bool IsActionCard => isAction;
    private bool isAction;
    public IAction SkillAction => skillAction;
    private IAction skillAction;
    public IReaction SkillReaction => skillReaction;
    private IReaction skillReaction;
    private PlayerController playerController;
    public PlayerCanvas playerCanvas => playerController.PlayerCanvas;
    private int ID;
    public void InitializeCard(PlayerController pc, IWeapon w, WeaponCard wc, int id)
    {
        playerController = pc;
        ID = id;
        skillAction = w.GetAction(id);
        skillName.text = skillAction.Name.ToUpper();
        actionCountAndStamina.text = skillAction.ActionCost + "A "
            + skillAction.STMCost + "STM";

        button.OnSelectEvent.AddListener(() =>
        {
            usedThisHover = true;
            playerController.ghost.STM += skillAction.STMCost;
            playerController.OnAbilityPressed(skillAction);
        });
        isAction = true;
    }

    public void InitializeCardForReactions(PlayerController pc, IWeapon weapon, int id)
    {
        playerController = pc;
        ID = id;
        skillReaction = weapon.GetReaction(id);
        skillName.text = skillReaction.Name;
        actionCountAndStamina.text = skillReaction.ActionCost + "A ";

        button.OnSelectEvent.AddListener(() =>
        {
            usedThisHover = true;
            playerController.OnReactionPressed(weapon.GetReaction(id));
        });
        isAction = false;
    }

    private bool usedThisHover;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isAction)
        {
            usedThisHover = false;
            playerController.ghost.STM -= skillAction.STMCost;
        }
            
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isAction)
        {
            if (!usedThisHover)
            {
                playerController.ghost.STM += skillAction.STMCost;
            }
        }
    }

}
