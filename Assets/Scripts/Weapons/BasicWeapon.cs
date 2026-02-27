using System;
using System.Text;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using System.Linq;
using UnityEngine.VFX;

public class BasicWeapon : MonoBehaviour, IWeapon
{
    public Hero Owner { get; private set; }
    [SerializeField] private WeaponData weaponData;
    public WeaponData WeaponInfo => weaponData;
    [SerializeField] private GameObject HitVFXPrefab;
    [SerializeField] private WeaponAttack basicAttack;
    public WeaponAttack BasicAttack => basicAttack;
    public TrailRenderer weaponTrail;
    [SerializeField] private List<GameObject> skillObjects;
    [SerializeField] private List<GameObject> reactionSkillObjects;
    [SerializeField] private Transform objectTransform;
    private WeaponFollow weaponFollow;

    void Awake()
    {
        weaponFollow = GetComponentInChildren<WeaponFollow>();
    }
    public int Range
    {
        get
        {
            int bonusRange = 0;
            if (Owner != null)
            {
                //Implement Range Buffs
            }
            if (ContainsAttribute(Attribute.Reach))
            {
                bonusRange += 1;
            }
            return weaponData.Range + bonusRange;
        }
    }
    public float ScalingFactor => weaponData.scalingFactor;
    public Stat ScalingStat => weaponData.scalingStat;
    public float BlockNegation => weaponData.blockNeg + 0.01f * Owner.DMGnegation;
    public float ParryNegation => weaponData.parryNeg; 
    public int SkillsKnown
    {
        get
        {
            int baseCount = 2;
            if (ContainsAttribute(Attribute.Skilled))
            {
                baseCount += 1;
            }
            if (ContainsAttribute(Attribute.Complex))
            {
                baseCount += 1;
            }   
            return baseCount;
        }
    }
    public int InHand
    {
        get
        {
            if (Owner.Hands.ElementAt(0) == this && Owner.Hands.ElementAt(1) == this)
            {
                return 2;
            }
            else if (Owner.Hands.ElementAt(0) == this)
            {
                return 0;
            }
            else if (Owner.Hands.ElementAt(1) == this)
            {
                return 1;
            }
            else
            {
                return -1;
            }
        }
    }

    public Transform ObjectTransform => objectTransform;
    public int BD => weaponData.BD;
    public int AD
    {
        get
        {
            if (Owner == null) return BD;
            else return (int) (BD + ScalingFactor * (float) Owner.GetStat(ScalingStat));
        }
    }

    public int ATK
    {
        get
        {
            if (Owner == null) return BD;
            else return (int) (BD + Owner.GetStat(ScalingStat));
        }
    }
    public string WeaponName => weaponData.name;

    public void EquipTo(Hero p, Transform Hand, int handID)
    {
        Debug.Log(p + " " + Hand + " " + handID);
        weaponFollow.Initialize(p.ObjectTransform, Hand, handID);
        Owner = p;
        if (ContainsAttribute(Attribute.Light)) p.ReceiveBuff(new LightBuff(this));
        if (ContainsAttribute(Attribute.Heavy)) p.ReceiveBuff(new HeavyBuff(this));
    }
    public void AssignPlayer(Hero p)
    {
        Owner = p;
        
    }
    public List<ISkillObj> GetSkillObjects()
    {
        List<ISkillObj> skillObjList = new List<ISkillObj>();
        foreach (GameObject g in skillObjects)
        {
            skillObjList.Add(g.GetComponent<ISkillObj>());
        }
        return skillObjList;
    }

    public List<IReactionSkillObj> GetReactionSkillObjects()
    {
        List<IReactionSkillObj> reactionSkillObjList = new List<IReactionSkillObj>();
        foreach (GameObject g in reactionSkillObjects)
        {
            reactionSkillObjList.Add(g.GetComponent<IReactionSkillObj>());
        }
        return reactionSkillObjList;
    }

    public IAction GetAction(int i)
    {
        if (i == 0)
        {
            return new BasicAttack(Owner, this, basicAttack, weaponData.basicAttackToken);
        }
        else
        {
            return GetSkillObjects().ElementAt(i - 1).GetSkillAction(this);
        }
    }

    public IReaction GetReaction(int i)
    {
        if (i == 0)
        {
            return new BlockReaction(Owner, this);
        }
        else if (i == 1)
        {
            return new DodgeReaction(Owner);
        }
        else if (i == 2)
        {
            if (ContainsAttribute(Attribute.Counter))
            {
                Debug.Log("Counter Parry Gotten");
                return new CounterParryReaction(Owner, this);
            } 
            else
            {
                return new ParryReaction(Owner, this);
            }
        }
        else
        {
            return GetReactionSkillObjects().ElementAt(i - 3).GetSkillReaction(this);
        }
    }
    
    public void TriggerHitVFX(Vector3 pos)
    {
        Instantiate(HitVFXPrefab, pos, Quaternion.identity);
    }

    public bool ContainsAttribute(Attribute attr)
    {
        return weaponData.WeaponAttributes.Contains(attr);
    }
    

    private class LightBuff : Buff
    {
        public override bool isType(BuffType t)
        {
            return t == BuffType.MoveSpeedInt;
        }
        public override float getModifierOfType(BuffType t)
        {
            if (t == BuffType.MoveSpeedInt)
            {
                return 1f;
            }
            else return 0f;
        }
        private ICharacter affectedCharacter;
        private IWeapon sourceWeapon;
        public LightBuff(IWeapon weapon)
        {
            sourceWeapon = weapon;
        }
        public override void OnApply(ICharacter c)
        {
            affectedCharacter = c;
        }
        public override void OnRemove()
        {
            if (affectedCharacter is Hero h)
            {
                h.Hands.Contains(sourceWeapon);
                affectedCharacter.ReceiveBuff(this);
            }
        }   
    }

    private class HeavyBuff : Buff
    {
        public override bool IsBuff => false;
        public override bool isType(BuffType t)
        {
            return t == BuffType.MoveSpeedPercent;
        }
        public override float getModifierOfType(BuffType t)
        {
            if (t == BuffType.MoveSpeedPercent)
            {
                return 0.5f;
            }
            else return 0f;
        }
        private ICharacter affectedCharacter;
        private IWeapon sourceWeapon;
        public HeavyBuff(IWeapon weapon)
        {
            sourceWeapon = weapon;
        }
        public override void OnApply(ICharacter c)
        {
            affectedCharacter = c;
        }
        public override void OnRemove()
        {
            if (affectedCharacter is Hero h)
            {
                h.Hands.Contains(sourceWeapon);
                affectedCharacter.ReceiveBuff(this);
            }
        }   
    }

    // private class ReachBuff : Buff
    // {
    //     public override bool IsBuff => false;
    //     public override bool isType(BuffType t)
    //     {
    //         return t == BuffType.RangeInt;
    //     }
    //     public override float getModifierOfType(BuffType t)
    //     {
    //         if (t == BuffType.RangeInt)
    //         {
    //             return 1f;
    //         }
    //         else return 0f;
    //     }
    //     private ICharacter affectedCharacter;
    //     private IWeapon sourceWeapon;
    //     public ReachBuff(IWeapon weapon)
    //     {
    //         sourceWeapon = weapon;
    //     }
    //     public override void OnApply(ICharacter c)
    //     {
    //         affectedCharacter = c;
    //     }
    //     public override void OnRemove()
    //     {
    //         if (affectedCharacter is Hero h)
    //         {
    //             h.Hands.Contains(sourceWeapon);
    //             affectedCharacter.ReceiveBuff(this);
    //         }
    //     }   
    // }
}