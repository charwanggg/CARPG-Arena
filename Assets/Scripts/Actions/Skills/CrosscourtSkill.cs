using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class CrosscourtSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Crosscourt";
    void Awake()
    {

    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new Crosscourt(weaponObj, SkillToken, this);
    }

    private class Crosscourt : IAction, SingleTarget
    {
        private CrosscourtSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int STMCost => 25;
        public bool IsAttack => true;
        public string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        public int ActionCost => 2;
        private float damage => weaponObj.ATK * 1.3f;
        
        private bool IsValidTarget(ICharacter target)
        {
            if (target == null || actor == null) return false;
            
            Vector2Int actorPos = actor.BoardPosition;
            Vector2Int targetPos = target.BoardPosition;
            
            if (actorPos.x == targetPos.x) return false;
            
            if (Mathf.Abs(actorPos.x - targetPos.x) <= 1) return false;
            
            if (Mathf.Abs(actorPos.y - targetPos.y) <= 3) return false;
            
            return true;
        }
        private ICharacter actor;
        private List<IActionBit> _bits;
        private ICharacter enemyTarget;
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
            HitBit hb = new HitBit()
            {
                Actor = actor,
                Damage = damage,
                Range = new Vector2Int(6767, 6767), 
                Target = enemyTarget,
                IsDeft = true
            };
            _bits.Add(hb);
        }
        internal Crosscourt(IWeapon wObj, GameObject t, CrosscourtSkill skObj)
        {
            actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }

        public IEnumerator ResolveCoroutine
        {
            get
            {
                actor.ConsumeSTM(STMCost);
                actor.Animator.PlayAnim(skillObj.animClip);

                skillObj.SlashVFX.enabled = true;
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                yield return new WaitForSeconds(0.25f);

                string info = "";
                IActionBit bit = Bits.ElementAt(0);
                bit.Resolve(out info);
                if (info == "hit")
                {
                    skillObj.HitVFX.enabled = true;
                    skillObj.HitVFX.Play();
                    skillObj.HitVFX.transform.position = ((HitBit)bit).Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                    actor.HandleOnHit();
                }

                yield return new WaitForSeconds(1f);
                skillObj.SlashVFX.Stop();
                skillObj.HitVFX.Stop();
            }
        }

        public void TargetCharacter(ICharacter character)
        {
            if (IsValidTarget(character))
            {
                enemyTarget = character;
                CreateBits();
            }
            else
            {
                Debug.Log("Invalid Crosscourt target");
                enemyTarget = null;
                _bits = null;
            }
        }

        public IAction Copy()
        {
            Crosscourt ret = new Crosscourt(weaponObj, Token, skillObj);
            ret.TargetCharacter(enemyTarget);
            return ret;
        }
        public bool isInputComplete => (enemyTarget != null);
        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTarget(this);
        }
    }
}