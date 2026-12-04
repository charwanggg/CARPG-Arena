using UnityEngine;

[CreateAssetMenu(fileName = "New Stat Up", menuName = "CARPG/Items/Stat Up")]
public sealed class StatUpItemDefinition : ItemDefinition
{
    [SerializeField] private Stat statUpStat;
    [SerializeField, Min(1)] private int statUpAmount = 1;

    public override ItemCategory Category => ItemCategory.StatUp;
    public Stat StatUpStat => statUpStat;
    public int StatUpAmount => statUpAmount;
}
