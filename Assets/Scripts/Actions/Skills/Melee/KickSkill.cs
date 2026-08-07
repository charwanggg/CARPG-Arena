using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class KickSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject kickVFX;

    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Kick";
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new Kick(Weapon, this);
    }

    private class Kick : WeaponAction, SingleTarget
    {
        private KickSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 1;
        public override int STMCost => 10;
        public override bool IsAttack => true;
        public override int TargetRange => WeaponData.Range;
        private float damage => Owner.STR;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
        public override List<IActionBit> Bits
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
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = damage,
                Range = TargetRange,
                Target = Target
            };
            _bits.Add(hb);
        }
        internal Kick(IWeapon wObj, KickSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.ConsumeSTM(STMCost);
                ActionUser.FaceTransform(Target.ObjectTransform);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);

                yield return new WaitForSeconds(0.4f);
                string info = "";

                Instantiate(skillObj.kickVFX, ActionUser.GetProjectileSpawnPoint(Target.ObjectTransform.position), 
                        Quaternion.LookRotation(Target.ObjectTransform.position - ActionUser.ObjectTransform.position));
                
                Bits[0].Resolve(out info);
                if (info == "hit")
                {   
                    Weapon.TriggerHitVFX(Target.GetModelCenter());
                    if (Target is Actor c)
                    {
                        c.TakePoiseDamage(15);
                    }
                }

                yield return new WaitForSeconds(0.2f);
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public override SimpleAction Copy()
        {
            Kick ret = new Kick(Weapon, skillObj);
            return ret;
        }

        public override bool isInputComplete => (Target != null);

        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
}
}


