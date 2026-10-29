using UnityEngine;

public class Immobilize : Buff
{
    public GameObject Icon { get; }
    public override bool isType(BuffType t)
    {
        return t == BuffType.Immobilize;
    }
    public override float getModifierOfType(BuffType t)
    {
        return 0f;
    }
    public override bool IsBuff => false;
    private BuffVFX vfxprefab;
    public Immobilize(int roundDur, BuffVFX prefab)
    {
        Name = "Immobilize";
        Duration = BattleDuration.Rounds(roundDur);
        vfxprefab = prefab;
    }
    public override void OnApply(Actor c)
    {
        if (vfxprefab != null)
        {
            BuffVFX instance = UnityEngine.Object.Instantiate(vfxprefab, c.ObjectTransform);
            instance.transform.localPosition = Vector3.zero;
            instance.SubscribeToBuff(this);
        }
            
    }
}
