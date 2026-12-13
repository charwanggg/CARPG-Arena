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

    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    public string SkillName => skillData.DisplayName;
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new Kick(Weapon, this);
    }

    private class Kick : SkillAction, SingleTarget, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private KickSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 10);
        public override bool IsAttack => true;
        public override int TargetRange => 1;
        public float Damage(int ind = 0) => ind == 0 ? Owner.STR : 0f;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override string Description => SkillData.ParseDescriptionAction(this, skillObj.skillData);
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
                Damage = Damage(),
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
            SourceSkill = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.FaceTransform(Target.ObjectTransform);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);

                yield return new WaitForSeconds(0.4f);
                string info = "";

                Instantiate(skillObj.kickVFX, ActionUser.GetProjectileSpawnPoint(Target.ObjectTransform.position), 
                        Quaternion.LookRotation(Target.ObjectTransform.position - ActionUser.ObjectTransform.position));

                Bits[0].Resolve(out info);
                if (info == "hit")
                {   
                    if (Target is Actor c)
                    {
                        c.TakePoiseDamage(15);
                    }
                }

                yield return new WaitForSeconds(0.3f);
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


