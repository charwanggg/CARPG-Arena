using UnityEngine;
using Unity.UI;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class SkillCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TextMeshProUGUI skillName;
    [SerializeField] private TextMeshProUGUI actionCountAndStamina;
    [SerializeField] private TextMeshProUGUI descriptor;
    [SerializeField] private TextMeshProUGUI description;
    [SerializeField] private Button button;
    private IAction skill;
    private PlayerController playerController;
    private int ID;
    public void InitializeCard(PlayerController pc, int id)
    {
        playerController = pc;
        ID = id;
        skill = playerController.AssignedCharacter.GetActionByID(id);
        skillName.text = skill.name;
        actionCountAndStamina.text = skill.ActionCost + "A "
            + skill.STMCost + "STM";
        descriptor.text = "";
        //description.text = skill.description;

        // Debug.Log(playerController.AssignedCharacter.GetAction)

        button.onClick.AddListener(() =>
        {
            usedThisHover = true;
            playerController.ghost.STM += skill.STMCost;
            playerController.OnAbilityPressed(id);
        });
    }

    private bool usedThisHover;

    public void OnPointerEnter(PointerEventData eventData)
    {
        usedThisHover = false;
        playerController.ghost.STM -= skill.STMCost;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!usedThisHover)
        {
            playerController.ghost.STM += skill.STMCost;
        }
    }

}
