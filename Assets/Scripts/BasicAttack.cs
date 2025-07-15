using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class BasicAttack : IAction
{
    public string name => "Basic Attack";
    public GameObject token { get; private set; }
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
    private List<IActionBit> _bits;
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
        HitBit hb = new HitBit(actor, AD)
        {
            Range = weaponData.range,
        };
        hb.SetVFX(hitVFX);
        _bits.Add(hb);
        if (target != null)
        {
            foreach (IActionBit a in _bits)
            {
                ((HitBit)a).Target = this.target;
            }
        }
    }

    public BasicAttack(Hero a, int ad, WeaponData weapon, VisualEffect v)
    {
        actor = a;
        weaponData = weapon;
        AD = ad;
        hitVFX = v;
    }
    public BasicAttack(Hero a, int ad, WeaponData weapon, VisualEffect v, GameObject t)
    {
        actor = a;
        weaponData = weapon;
        AD = ad;
        hitVFX = v;
        token = t;
    }
    public void SetTarget(ICharacter t)
    {
        target = t;
    }
    public IAction Copy()
    {
        return new BasicAttack(actor, AD, weaponData, hitVFX, token);
    }
}