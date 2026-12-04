using System;
using UnityEngine;


public abstract class DamageNegationBuff : Buff
{
    public abstract float GetNegationBuff(HitInfo hitInfo);
}