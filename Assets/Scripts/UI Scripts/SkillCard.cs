using UnityEngine;
using Unity.UI;
using TMPro;
using UnityEngine.UI;

public class SkillCard : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI skillName;
    [SerializeField] private TextMeshProUGUI actionCountAndStamina;
    [SerializeField] private TextMeshProUGUI descriptor;
    [SerializeField] private TextMeshProUGUI description;
    [SerializeField] private Button button;
    private ISkillObj skillObj;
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
        description.text = skill.description;

        // Debug.Log(playerController.AssignedCharacter.GetAction)

        button.onClick.AddListener(() => playerController.OnAbilityPressed(id));
    }
}
