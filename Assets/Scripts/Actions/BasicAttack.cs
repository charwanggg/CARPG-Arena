using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class BasicAttack : IAction, SingleTarget
{
    public string name => "Basic Attack";
    public GameObject Token { get; set; }
    public WeaponData weaponData { get; private set; }
    public string description
    {
        get
        {
            StringBuilder desc = new StringBuilder();
            desc.AppendLine(actor.Name + " " + name + " | " + ActionCost + "A | " + AD + " DMG");
            return desc.ToString();
        }
    }
    public int ActionCost => weaponData.baActionCount;
    public int STMCost => 0;
    public bool IsAttack => true;
    private Hero actor;
    private ICharacter enemyTarget;
    private int AD;
    private VisualEffect hitVFX;
    private AnimationClip AttackAnimation;
    private List<IActionBit> _bits;
    private IWeapon weaponObj;
    public List<IActionBit> bits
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
    public BasicAttack(Hero a, IWeapon weapon, GameObject t)
    {
        actor = a;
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
        HitBit hb = new HitBit()
        {
            Actor = actor,
            Damage = AD,
            Range = weaponData.range,
        };
        _bits.Add(hb);
        if (enemyTarget != null)
        {
            foreach (IActionBit a in _bits)
            {
                ((HitBit)a).Target = this.enemyTarget;
            }
        }
    }

    public IEnumerator ResolveCoroutine
    {
        get
        {
            actor.Animator.PlayAnim(AttackAnimation);
            yield return new WaitForSeconds(0.5f);
            string info = "";
            bits.ElementAt(0).Resolve(out info);
            if (info == "hit")
            {
                hitVFX.enabled = true;
                hitVFX.transform.position = enemyTarget.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                hitVFX.Play();
            }
            yield return new WaitForSeconds(1f);
            hitVFX.Stop();
        }
    }

    public void TargetCharacter(ICharacter t)
    {
        enemyTarget = t;
    }

    public IAction Copy()
    {
        return new BasicAttack(actor, weaponObj, Token);
    }

    public bool isInputComplete => (enemyTarget != null);
    public void HandleInput(PlayerController pc)
    {
        pc.HandleSingleTarget(this);
    }
}