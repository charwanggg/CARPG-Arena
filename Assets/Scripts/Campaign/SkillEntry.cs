using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class SkillEntry : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TextMeshProUGUI skillNameText;
    [SerializeField] private TextMeshProUGUI skillACSTM;
    [SerializeField] private GameObject removalButton;

    private void OnEnable()
    {
        SetRemovalButtonVisible(false);
    }

    private void OnDisable()
    {
        SetRemovalButtonVisible(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        SetRemovalButtonVisible(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetRemovalButtonVisible(false);
    }

    private void SetRemovalButtonVisible(bool visible)
    {
        if (removalButton != null)
            removalButton.SetActive(visible);
    }

    public void InitializeSkillEntry(int skillID, WeaponType weaponType, SkillRegistry registry)
    {
        InitializeSkillEntry(registry?.GetBuildSkillData(skillID, weaponType));
    }

    public void InitializeSkillEntry(SkillData skillData)
    {
        skillNameText.text = skillData?.DisplayName ?? string.Empty;
        skillACSTM.text = skillData != null ? $"<sprite name=\"actionenergy\">{skillData.ActionCost} \n<sprite name=\"stamina\">{skillData.STMCost} " : string.Empty;
    }
}
