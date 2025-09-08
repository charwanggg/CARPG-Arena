using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class GashingSteelSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string Name => "Gashing Steel";
    public float stacks { get; private set; }
    void Awake()
    {

    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new GashingSteel(weaponObj, SkillToken, this);
    }

    private class GashingSteel : IAction, SingleTarget
    {
        private GashingSteelSkill skillObj;
        public string name => skillObj.Name;
        public GameObject Token => skillObj.SkillToken;
        public int STMCost => 10;
        public bool IsAttack => true;
        public string description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine(actor.name + " " + name + " | " + ActionCost + "A | " + damage + " DMG");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        public int ActionCost => 1;
        private float damage => weaponObj.ATK * 0.5f;
        private ICharacter actor;
        private Vector2Int targetDirection;
        private Vector2Int origin;
        private List<IActionBit> _bits;
        private ICharacter enemyTarget;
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
                Damage = damage * (1f + 0.5f * skillObj.stacks),
                Range = WeaponData.range,
                Target = enemyTarget
            };
            _bits.Add(hb);
        }
        internal GashingSteel(IWeapon wObj, GameObject t, GashingSteelSkill skObj)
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
                IActionBit bit = bits.ElementAt(0);

                ((HitBit)bit).Damage = damage * (1f + 0.25f * skillObj.stacks);
                bit.Resolve(out info);
                if (info == "hit")
                {
                    skillObj.HitVFX.enabled = true;
                    skillObj.HitVFX.Play();
                    skillObj.HitVFX.transform.position = ((HitBit)bit).Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                }

                yield return new WaitForSeconds(1f);
                skillObj.SlashVFX.Stop();
                skillObj.HitVFX.Stop();
            }
        }

        public void TargetCharacter(ICharacter character)
        {
            enemyTarget = character;
            CreateBits();
        }
        
        public IAction Copy()
        {
            GashingSteel ret = new GashingSteel(weaponObj, Token, skillObj);
            ret.TargetCharacter(enemyTarget);
            return ret;
        }
    }
}
