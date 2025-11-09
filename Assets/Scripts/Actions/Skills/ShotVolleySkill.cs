using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class ShotVolleySkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Shot Volley";
    void Awake()
    {

    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new ShotVolley(weaponObj, SkillToken, this);
    }

    private class ShotVolley : IAction, SingleTarget
    {
        private ShotVolleySkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int STMCost => 25;
        public bool IsAttack => true;
        public string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine(Actor.Name + " " + Name + " | " + ActionCost + "A | " + (damage * 100f).ToString("0") + "% ATK per hit");
                desc.AppendLine("Hits: 2. Range: 3. If target is within Range 3/2/1 deal 1/2/3x damage.");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        public int ActionCost => 3;
        private float damage => weaponObj.ATK * 0.3f;
        public ICharacter Actor { get; private set; }
        private List<IActionBit> _bits;
        public ICharacter Target { get; private set; }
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
            //Get Actor and Target Positions
            int actorX = Actor.BoardPosition.x;
            int actorY = Actor.BoardPosition.y;
            int targetX = Target.BoardPosition.x;
            int targetY = Target.BoardPosition.y;
            //Get change in x and y of characters
            int deltaX = Math.Abs(targetX - actorX);
            int deltaY = Math.Abs(targetY - actorY);
            int range = Math.Max(deltaX, deltaY);
            int damageMultiplyer = 4 - range;
            if(range <= 3)
            {
                for (int i = 0; i < 2; i++) {
                    HitBit hb = new HitBit()
                    {
                        Actor = Actor,
                        Damage = damage * damageMultiplyer,
                        Range = new Vector2Int(3, 3),
                        Target = Target
                    };
                    _bits.Add(hb);
                }
            }

            
        }
        internal ShotVolley(IWeapon wObj, GameObject t, ShotVolleySkill skObj)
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
                Actor.Animator.PlayAnim(skillObj.animClip);

                skillObj.SlashVFX.enabled = true;
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                yield return new WaitForSeconds(0.25f);

                foreach (IActionBit bit in Bits)
                {
                    string info;
                    bit.Resolve(out info);
                    if (info == "hit")
                    {
                        skillObj.HitVFX.enabled = true;
                        skillObj.HitVFX.Play();
                        skillObj.HitVFX.transform.position = ((HitBit)bit).Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                    }
                    yield return new WaitForSeconds(0.1f);
                }

                yield return new WaitForSeconds(1f);
                skillObj.SlashVFX.Stop();
                skillObj.HitVFX.Stop();
            }
        }

        public void TargetCharacter(ICharacter character)
        {
            Target = character;
            CreateBits();
        }
        
        public IAction Copy()
        {
            ShotVolley ret = new ShotVolley(weaponObj, Token, skillObj);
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