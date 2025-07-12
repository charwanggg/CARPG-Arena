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
    private Hero player;
    [SerializeField] private WeaponData weaponData;
    [SerializeField] private VisualEffect AttackVFX;
    private List<IAction> actionList;
    
    void Start()
    {
        AttackVFX.enabled = false;
        ResetActionList();
    }
    public void AssignPlayer(Hero p)
    {
        player = p;
        ResetActionList();
    }
    public float scalingFactor => weaponData.scalingFactor;
    public Stat scalingStat => weaponData.scalingStat;
    public int BD => weaponData.BD;
    public int AD
    {
        get
        {
            if (player == null)
            {
                return BD;
            }
            else
            {
                return (int) (BD + scalingFactor * (float) player.GetStat(scalingStat));
            }
        }
    }

    public string name => _name;
    public int range => 5;

    private void ResetActionList() {
        actionList = new List<IAction>
        {
            new BasicAttack(player, AD, weaponData, AttackVFX, weaponData.basicAttackToken)
        };
    }

    public List<IAction> GetActionList()
    {
        return actionList;
    }

    //GetAction Item 
    public IAction GetTargetedAction(int i, ICharacter target)
    {
        BasicAttack action;
        if (i > actionList.Count)
        {
            action = (BasicAttack) actionList.ElementAt(0).Copy();
            action.SetTarget(target);
            
            return action;
        }
        action = (BasicAttack) actionList.ElementAt(i).Copy();
        action.SetTarget(target);
        return action;
    }

    public IAction GetRawAction(int i)
    {
        if (i > actionList.Count)
        {
            return actionList.ElementAt(0).Copy();;
        }
        return actionList.ElementAt(i).Copy();
    }
    
}