using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class GrandArcSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Grand Arc";
    void Awake()
    {

    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new GrandArc(weaponObj, this);
    }

    private class GrandArc : IAction, SingleTarget
    {
        private GrandArcSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => weaponObj.WeaponInfo.baActionCount;
        public int STMCost => 20;
        public int TargetRange => weaponObj.WeaponInfo.Range;
        public bool IsAttack => true;
        public string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        private float damage => weaponObj.AD * 1.25f;
        public ICharacter Actor { get; private set; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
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
        private void CreateBits()
        {
            _bits = new List<IActionBit>();
            IHitBit hb = new SingleTargetHit()
            {
                Actor = Actor,
                Damage = damage,
                Range = new Vector2Int(TargetRange, TargetRange),
                Target = Target
            };       
            _bits.Add(hb);     
        }
        internal GrandArc(IWeapon wObj, GrandArcSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }

        public IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(skillObj.animClip);
                
                int minX = Mathf.Min(Actor.BoardPosition.x, Target.BoardPosition.x);
                int maxX = Mathf.Max(Actor.BoardPosition.x, Target.BoardPosition.x);
                int minY = Mathf.Min(Actor.BoardPosition.y, Target.BoardPosition.y);
                int maxY = Mathf.Max(Actor.BoardPosition.y, Target.BoardPosition.y);
                
                int inBetweenUnits = 0;
                for (int i = minX; i <= maxX; i++)
                {
                    for (int j = minY; j <= maxY; j++)
                    {
                        if (BattleField.Instance.Board[i, j].onThisSpace != null)
                        {
                            inBetweenUnits++;
                        }
                    }
                }

                if (inBetweenUnits == 3)
                {
                    ((SingleTargetHit) Bits.ElementAt(0)).TrueStrike = 0.2f;
                }


                yield return new WaitForSeconds(0.7f);
                string info;
                Bits.ElementAt(0).Resolve(out info);
                weaponObj.HitVFX.Play();

                if (info == "hit")
                {
                    if (Target is Hero h)
                    {
                        h.ChangeActionCount(-1);
                    } 
                }
            }
        }

        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }

        public void TargetCharacter(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        
        public IAction Copy()
        {
            GrandArc ret = new GrandArc(weaponObj, skillObj);
            ret.TargetCharacter(Target);
            return ret;
        }
        public bool isInputComplete => (Target != null);
        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTarget(this);
        }
    }
}