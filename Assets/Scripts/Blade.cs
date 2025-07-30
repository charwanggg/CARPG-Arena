using System;
using System.Text;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using System.Linq;
using UnityEngine.VFX;

public class Blade :  MonoBehaviour, IWeapon
{
    [SerializeField] private string _name;
    public Hero Owner { get; private set; }
    [SerializeField] private WeaponData weaponData;
    public WeaponData WeaponInfo => weaponData;
    public float ScalingFactor => weaponData.scalingFactor;
    public Stat ScalingStat => weaponData.scalingStat;
    [SerializeField] private VisualEffect hitVFX;
    public VisualEffect HitVFX => hitVFX;
    [SerializeField] private AnimationClip basicAttackAnim;
    [SerializeField] private List<GameObject> skillObjects;
    public AnimationClip BasicAttackAnimation => basicAttackAnim;
    private List<IAction> actionList;
    
    void Start()
    {
        hitVFX.enabled = false;
        ResetActionList();
    }
    public void AssignPlayer(Hero p)
    {
        Owner = p;
        ResetActionList();
    }
    public int BD => weaponData.BD;
    public int AD
    {
        get
        {
            if (Owner == null)
            {
                return BD;
            }
            else
            {
                return (int) (BD + ScalingFactor * (float) Owner.GetStat(ScalingStat));
            }
        }
    }

    public int ATK
    {
        get
        {
            if (Owner == null)
            {
                return BD;
            }
            else
            {
                return (int) (BD + Owner.GetStat(ScalingStat));
            }
        }
    }

    public string Name => _name;

    private void ResetActionList()
    {
        actionList = new List<IAction>
        {
            new BasicAttack(Owner, this, weaponData.basicAttackToken)
        };
        foreach (GameObject g in skillObjects)
        {
            actionList.Add(g.GetComponent<ISkillObj>().GetSkillAction(this));
        }
        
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

    public List<IAction> GetActionList()
    {
        return actionList;
    }
    
    public IAction GetRawAction(int i)
    {
        foreach (IAction action in actionList)
        {
            Debug.Log(action.name);
        }
        if (i > actionList.Count)
        {
            return actionList.ElementAt(0).Copy();
        }
        return actionList.ElementAt(i).Copy();
    }
    
}