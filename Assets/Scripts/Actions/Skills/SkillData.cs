using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "New SkillData", menuName = "SkillData", order = 500)]
public class SkillData : ScriptableObject
{
    [SerializeField] private int skillID;
    [SerializeField] private WeaponType weaponType;
    [SerializeField] private SkillSlotType skillSlotType;
    [SerializeField] private string displayName;
    [TextArea]
    [SerializeField] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField] private int actionCost;
    [SerializeField] private int stmCost;
    [FormerlySerializedAs("HitCount")]
    [SerializeField] private int hitCount;
    [SerializeField] private List<float> importantNumbers;
    

    public int SkillID => skillID;
    public WeaponType WeaponType => weaponType;
    public SkillSlotType SkillSlotType => skillSlotType;
    public string DisplayName => displayName;
    public string Description => description;
    public Sprite Icon => icon;
    public int ActionCost => actionCost;
    public int STMCost => stmCost;
    public int HitCount => hitCount;
    public IReadOnlyList<float> ImportantNumbers => importantNumbers;

    public static string ParseDescriptionAction(SimpleAction sa, SkillData skillData) =>
        ParseDescription(skillData, () => sa.TargetRange, sa as IDamaging);

    public static string ParseDescriptionReaction(SkillData skillData, int targetRange = 0) =>
        ParseDescription(skillData, () => targetRange, null);

    private static string ParseDescription(SkillData skillData, Func<int> getTargetRange, IDamaging damagingAction)
    {
        if (skillData == null || skillData.Description == null)
        {
            return null;
        }

        string parsedDescription = Regex.Replace(
            skillData.Description,
            @"\{Damage(?:\s+(-?\d+))?\}",
            match =>
            {
                float damage = 0f;
                if (damagingAction != null)
                {
                    damage = match.Groups[1].Success
                        ? damagingAction.Damage(int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture))
                        : damagingAction.Damage();
                }

                int displayedDamage = (int)(damage + 0.001f);
                return $"<b><color=yellow>{displayedDamage.ToString(CultureInfo.InvariantCulture)}</color></b>";
            });

        parsedDescription = Regex.Replace(
            parsedDescription,
            @"\{Num\s+(\d+)\s+as\s+(Percent|int)\}",
            match =>
            {
                // Description placeholders are one-based (for example, {Num 1 as int}).
                int numberIndex = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) - 1;
                float number = numberIndex >= 0 &&
                               skillData.ImportantNumbers != null &&
                               numberIndex < skillData.ImportantNumbers.Count
                    ? skillData.ImportantNumbers[numberIndex]
                    : 0f;

                bool asPercent = match.Groups[2].Value == "Percent";
                int displayedNumber = asPercent ? (int)(number * 100f) : (int)number;
                return displayedNumber.ToString(CultureInfo.InvariantCulture) +
                       (asPercent ? "%" : string.Empty);
            });

        parsedDescription = parsedDescription.Replace("{Hit}", "<sprite name=\"hit\"> ");
        parsedDescription = parsedDescription.Replace("{ActionEnergy}", "<sprite name=\"actionenergy\">");
        if (parsedDescription.Contains("{Range}"))
        {
            parsedDescription = parsedDescription.Replace(
                "{Range}",
                $"{getTargetRange().ToString(CultureInfo.InvariantCulture)} <sprite name=\"range\"> ");
        }

        return Regex.Replace(parsedDescription, @"\*([^*]+)\*", "<b>$1</b>");
    }
}
