using UnityEngine;
using Unity.UI;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using NUnit.Framework;

public class SkillCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TextMeshProUGUI skillName;
    [SerializeField] private TextMeshProUGUI actionCountAndStamina;
    [SerializeField] private TextMeshProUGUI descriptor;
    [SerializeField] private TextMeshProUGUI description;
    [SerializeField] private Button button;

    private bool isAction;
    private IAction skillAction;
    private IReaction skillReaction;
    private PlayerController playerController;
    private int ID;
    public void InitializeCard(PlayerController pc, int id)
    {
        playerController = pc;
        ID = id;
        skillAction = playerController.AssignedCharacter.GetActionByID(id);
        skillName.text = skillAction.Name;
        actionCountAndStamina.text = skillAction.ActionCost + "A "
            + skillAction.STMCost + "STM";
        descriptor.text = "";
        //description.text = skill.description;

        button.onClick.AddListener(() =>
        {
            usedThisHover = true;
            playerController.ghost.STM += skillAction.STMCost;
            playerController.OnAbilityPressed(id);
        });
        isAction = true;
    }

    public void InitializeCardForReactions(PlayerController pc, int id)
    {
        playerController = pc;
        ID = id;
        skillReaction = playerController.AssignedCharacter.GetReactionByID(id);
        skillName.text = skillReaction.Name;
        actionCountAndStamina.text = skillReaction.ActionCost + "A ";
            // + skillReaction.STMCost + "STM";
        descriptor.text = "";

        button.onClick.AddListener(() =>
        {
            usedThisHover = true;
            //playerController.ghost.STM += skillAction.STMCost;
            playerController.OnReactionPressed(id);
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
