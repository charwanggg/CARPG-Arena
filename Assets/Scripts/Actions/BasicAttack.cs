using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class BasicAttack : IAction, SingleTarget
{
    public string Name => "Basic Attack";
    public GameObject Token { get; set; }
    public WeaponData weaponData { get; private set; }
    public string Description
    {
        get
        {
            // StringBuilder desc = new StringBuilder();
            // desc.AppendLine(actor.Name + " " + name + " | " + ActionCost + "A | " + AD + " DMG");
            return "";
        }
    }
    public int ActionCost => weaponData.baActionCount;
    public int STMCost => 0;
    public bool IsAttack => true;
    public ICharacter Actor { get; private set; }
    public ITargetable Target { get; private set; }
    private int AD;
    private VisualEffect hitVFX;
    private AnimationClip AttackAnimation;
    private List<IActionBit> _bits;
    private IWeapon weaponObj;
    public List<IActionBit> Bits
    {
        get
        {
            if (_bits == null)
            {
                CreateBits();
            }
            return _bits;
        }
    }
    public BasicAttack(ICharacter a, IWeapon weapon, GameObject t)
    {
        Actor = a;
        weaponObj = weapon;
        weaponData = weapon.WeaponInfo;
        AD = weapon.AD;
        hitVFX = weapon.HitVFX;
        AttackAnimation = weapon.BasicAttackAnimation;
        Token = t;
    }
    private void CreateBits()
    {
        _bits = new List<IActionBit>();
        IHitBit hb = new SingleTargetHit()
        {
            Actor = Actor,
            Damage = AD,
            Range = weaponData.range,
        };
        _bits.Add(hb);
        if (Target != null)
        {
            foreach (IActionBit a in _bits)
            {
                ((SingleTargetHit)a).Target = this.Target;
            }
        }
    }

    public IEnumerator ResolveCoroutine
    {
        get
        {
            //Debug.Log(Actor.CharAnimator);
            
            Actor.CharAnimator.PlayAnim(AttackAnimation);
            yield return new WaitForSeconds(1.0f);
            weaponObj.SlashVFX.enabled = true;
            // weaponObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);
            weaponObj.SlashVFX.Play();
            string info = "";
            Bits.ElementAt(0).Resolve(out info);
            //yield return new WaitForSeconds(0.1f);
            if (info == "hit")
            {
                hitVFX.enabled = true;
                hitVFX.transform.position = Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                hitVFX.Play();
            }
            
            yield return new WaitForSeconds(1f);
            hitVFX.Stop();
            weaponObj.SlashVFX.Stop();
        }
    }

    public void TargetCharacter(ITargetable t)
    {
        Target = t;
    }

    public IAction Copy()
    {
        return new BasicAttack(Actor, weaponObj, Token);
    }

    public bool isInputComplete => (Target != null);
    public void HandleInput(PlayerController pc)
    {
        pc.HandleSingleTarget(this);
    }
}