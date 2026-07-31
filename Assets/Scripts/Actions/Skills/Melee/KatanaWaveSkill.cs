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
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Katana Wave";
    private bool subscribed;
    public int Stacks => stacks;
    private int stacks;
    public void Awake()
    {
        subscribed = false;
    }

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

    private class KatanaWave : WeaponAction, SingleTarget
    {
        private KatanaWaveSkill skillObj;
        public bool IsFromSkill(KatanaWaveSkill sk)
        {
            return ReferenceEquals(skillObj, sk);
        }
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 1;
        public override int STMCost => 15;
        public override bool IsAttack => true;
        public override int TargetRange => 3;
        private float damage => Weapon.ATK * 0.5f;
        private float enhancedDamage => Weapon.ATK * 0.8f;
        public bool isEmpowered;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }

        private List<IActionBit> _bits;

        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Describe what the skill does.");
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
                Damage = damage,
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
                    ((IHitBit) Bits[0]).Damage = 0.8f * Weapon.ATK;
                } 
                else
                {
                    skillObj.AddStack();
                }
                
                ActionUser.ConsumeSTM(STMCost);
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

                float travelDuration = isEmpowered ? 0.2f : 0.3f;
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
                    Weapon.TriggerHitVFX(hb.Target.GetModelCenter());
                    if (isEmpowered)
                    {
                        if (Target is Actor a)
                        {
                            a.ReceiveBuff(new Crippled());
                        }
                    }
                }
                yield return new WaitForSeconds(0.1f);
                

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
