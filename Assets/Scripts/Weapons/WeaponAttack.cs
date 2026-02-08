using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public abstract class WeaponAttack : ScriptableObject
{
    public AnimationClip AttackAnimation;
    public abstract IEnumerator BasicAttackCoroutine(IWeapon weapon, List<IActionBit> Bits);
}


