using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class KatanaWaveSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public AnimationClip empoweredClip;
    [SerializeField] public GameObject defaultWave;
    [SerializeField] public GameObject empoweredWave;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    public string SkillName => skillData.DisplayName;
    public int Stacks => stacks;
    private int stacks;
    public void AddStack()
    {
        stacks++;
    }

    public void ClearStacks()
    {
        stacks = 0;
    }
    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new KatanaWave(weapon, this);
    }

    private class KatanaWave : SkillAction, SingleTarget, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private KatanaWaveSkill skillObj;
        public bool IsFromSkill(KatanaWaveSkill sk)
        {
            return ReferenceEquals(skillObj, sk);
        }
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 15);
        public override bool IsAttack => true;
        public override int TargetRange => 3;
        public float Damage(int ind = 0)
        {
            return ind switch
            {
                0 => Weapon.ATK * 0.5f,
                1 => Weapon.ATK * 0.8f,
                _ => 0f,
            };
        }
        public bool isEmpowered;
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
                Damage = Damage(),
                Weapon = Weapon,
                Range = TargetRange,
                Target = this.Target,
            };
            _bits.Add(hb);
        }

        internal KatanaWave(IWeapon weapon, KatanaWaveSkill skill)
        {
            ActionUser = weapon.Owner;
            Weapon = weapon;
            Owner = weapon.Owner;
            skillObj = skill;
            SourceSkill = skill;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                bool isEmpowered = false;
                if (skillObj.Stacks == 2)
                {
                    isEmpowered = true;
                    skillObj.ClearStacks();
                    ((IHitBit) Bits[0]).Damage = Damage(1);
                } 
                else
                {
                    skillObj.AddStack();
                }
                
                ActionUser.CharAnimator.PlayAnim(isEmpowered ? skillObj.empoweredClip : skillObj.animClip);
                ActionUser.FaceTransform(Target.ObjectTransform);

                yield return new WaitForSeconds(isEmpowered ? 0.75f : 0.3f);

                GameObject bullet = Instantiate(isEmpowered ? skillObj.empoweredWave : skillObj.defaultWave);
                Transform t = Target.ObjectTransform;

                Vector3 start = ActionUser.GetModelCenter();
                Vector3 end = t.position;
                end.y = start.y;

                bullet.transform.position = start;

                Vector3 direction = (end - start).normalized;
                bullet.transform.forward = direction;

                // yield return new WaitForSeconds(0.1f);

                float travelDuration = isEmpowered ? 0.2f : 0.4f;
                float elapsed = 0f;

                while (elapsed < travelDuration)
                {
                    elapsed += Time.deltaTime;
                    float progress = Mathf.Clamp01(elapsed / travelDuration);
                    bullet.transform.position = Vector3.Lerp(start, end, progress);

                    yield return null;
                }
                bullet.transform.position = end;

                SingleTargetHit hb = (SingleTargetHit) Bits.ElementAt(0);
                string info;
                hb.Resolve(out info);
                if (info == "hit")
                {
                    if (isEmpowered)
                    {
                        if (Target is Actor a)
                        {
                            a.ReceiveBuff(new Crippled());
                        }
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
            KatanaWave copy = new KatanaWave(Weapon, skillObj);
            copy.TargetTargetable(Target);
            return copy;
        }

        public override bool isInputComplete => Target != null;

        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
    }
}
