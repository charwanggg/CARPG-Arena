using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class ColdballSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Coldball";
    void Awake()
    {
        HitVFX.enabled = false;
        SlashVFX.enabled = false;
    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new Coldball(weaponObj, SkillToken, this);
    }

    private class Coldball : IAction, SingleTarget
    {
        private ColdballSkill skillObj;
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
        public int ActionCost => weaponObj.WeaponInfo.baActionCount;
        private float damage => ((Hero)Actor).STR; 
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
            HitBit hb = new HitBit()
            {
                Actor = Actor,
                Damage = damage,
                Range = weaponObj.WeaponInfo.range,
                Target = Target
            };
            _bits.Add(hb);
        }
        internal Coldball(IWeapon wObj, GameObject t, ColdballSkill skObj)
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

                // skillObj.SlashVFX.enabled = true;
                // skillObj.SlashVFX.Play();
                // skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                yield return new WaitForSeconds(0.8f);
                string info = "";
                IActionBit bit = Bits.ElementAt(0);

                ((HitBit)bit).Damage = damage;
                bit.Resolve(out info);
                if (info == "hit")
                {
                    skillObj.HitVFX.enabled = true;
                    skillObj.HitVFX.Play();
                    skillObj.HitVFX.transform.position = ((HitBit)bit).Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                    if (Target is ICharacter tc)
                    {
                        DuelManager.Instance.Delay(tc, 2);
                    }
                }

                yield return new WaitForSeconds(1f);
                skillObj.SlashVFX.Stop();
                skillObj.HitVFX.Stop();
            }
        }

        public void TargetCharacter(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public IAction Copy()
        {
            Coldball ret = new Coldball(weaponObj, Token, skillObj);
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
