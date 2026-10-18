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
    private int roundsRemaining;
    private Actor appliedChar;
    private CylinderAuraVFX vfxprefab;
    private CylinderAuraVFX buffVFX;
    public Immobilize(int roundDur, CylinderAuraVFX prefab)
    {
        Name = "Immobilize";
        roundsRemaining = 1;
        vfxprefab = prefab;
    }
    public override void OnApply(Actor c)
    {
        appliedChar = c;
        if (vfxprefab != null)
        {
            buffVFX = UnityEngine.Object.Instantiate(vfxprefab);
            buffVFX.transform.SetParent(c.ObjectTransform);
            buffVFX.transform.position = c.ObjectTransform.position;
            buffVFX.Play();
        }
            
        DuelManager.Instance.OnRoundEnd += DurationTickDown;
    }
    public override void OnRemove()
    {
        if (buffVFX != null)
        {
            buffVFX.PlayReverse(true);
        }
        
        DuelManager.Instance.OnRoundEnd -= DurationTickDown;
    }

    public override void OnTrigger()
    {
        
    }

    private void DurationTickDown()
    {
        roundsRemaining--;
        if (roundsRemaining <= 0)
        {
            appliedChar.RemoveBuff(this);
        }
    }
}