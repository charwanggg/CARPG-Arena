using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class BasicAttack : IAction
{
    public string name => "Basic Attack";
    public GameObject token { get; set; }
    public WeaponData weaponData { get; private set; }
    public string description
    {
        get
        {
            StringBuilder desc = new StringBuilder();
            desc.AppendLine(actor.name + " " + name + " | " + ActionCost + "A | " + AD + " DMG");
            return desc.ToString();
        }
    }
    public int ActionCost => weaponData.baActionCount;
    public int STMCost => 0;
    public bool isAttack => true;
    private Hero actor;
    private ICharacter target;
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
    private void CreateBits()
    {
        _bits = new List<IActionBit>();
        HitBit hb = new HitBit()
        {
            Actor = actor,
            Damage = AD,
            Range = weaponData.range,
            ResolveDuration = 1f,
            Animation = AttackAnimation,
            HitVFX = hitVFX,
        };
        _bits.Add(hb);
        if (target != null)
        {
            foreach (IActionBit a in _bits)
            {
                ((HitBit)a).Target = this.target;
            }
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
        token = t;
    }
    public void SetTarget(ICharacter t)
    {
        target = t;
    }
    public IAction Copy()
    {
        return new BasicAttack(actor, weaponObj, token);
    }
}