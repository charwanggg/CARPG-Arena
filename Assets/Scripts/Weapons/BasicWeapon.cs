using System;
using System.Text;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using System.Linq;
using UnityEngine.VFX;

public class BasicWeapon : MonoBehaviour, IWeapon
{
    [SerializeField] private string _name;
    public Hero Owner { get; private set; }
    [SerializeField] private WeaponData weaponData;
    public WeaponData WeaponInfo => weaponData;
    public float ScalingFactor => weaponData.scalingFactor;
    public Stat ScalingStat => weaponData.scalingStat;
    [SerializeField] private VisualEffect hitVFX;
    public VisualEffect HitVFX => hitVFX;
    [SerializeField] private VisualEffect slashVFX;
    public VisualEffect SlashVFX => slashVFX;
    [SerializeField] private AnimationClip basicAttackAnim;
    [SerializeField] private List<GameObject> skillObjects;
    [SerializeField] private List<GameObject> reactionSkillObjects;
    public AnimationClip BasicAttackAnimation => basicAttackAnim;
    public float BlockNegation => weaponData.blockNeg + 0.01f * Owner.DMGnegation;
    public float ParryNegation => weaponData.parryNeg; 
    void Start()
    {
        hitVFX.enabled = false;
        slashVFX.enabled = false;
    }
    public void AssignPlayer(Hero p)
    {
        Owner = p;
    }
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

    public string WeaponName => _name;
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
            return new BasicAttack(Owner, this, weaponData.basicAttackToken);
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
            Debug.Log(i - 3);
            return GetReactionSkillObjects().ElementAt(i - 3).GetSkillReaction(this);
        }
    }
    
    public bool ContainsAttribute(Attribute attr)
    {
        return weaponData.WeaponAttributes.Contains(attr);
    }
    
}