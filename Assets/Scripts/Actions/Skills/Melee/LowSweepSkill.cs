using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class LowSweepSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VFXWrapper SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Low Sweep";
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new LowSweep(Weapon, SkillToken, this);
    }

    private class LowSweep : WeaponAction, SingleTarget
    {
        private LowSweepSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 2, stm: 20);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        private float damage => Weapon.ATK * 1.3f;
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
            SingleTargetHit hb = new SingleTargetHit()
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = damage,
                Range = TargetRange,
                Target = Target
            };
            _bits.Add(hb);
        }
        internal LowSweep(IWeapon wObj, GameObject t, LowSweepSkill skObj)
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
                ActionUser.ConsumeSTM(Cost.Stamina);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                ActionUser.FaceTransform(Target.ObjectTransform);
                
                yield return new WaitForSeconds(0.5f);

                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = ActionUser.GetModelCenter() - Vector3.up * 0.6f;

                string info;
                Bits[0].Resolve(out info);
                if (info == "hit")
                {
                    if (Target is Actor a)
                    {
                        a.ReceiveBuff(new LowSweepSlowDebuff(-0.5f, 1));
                        GameObject debuff = Instantiate(VFXManager.Instance.GetVFXByName("Debuff"));
                        debuff.GetComponent<BuffVFX>().Play();
                        debuff.AddComponent<SelfDestruct>();
                        debuff.transform.position = Target.ObjectTransform.position;

                        DuelManager.Instance.Delay(a, 1);
                    }
                    Weapon.TriggerHitVFX(Target.GetModelCenter());
                }

                yield return new WaitForSeconds(0.5f);
            }
        }
        public void TargetTargetable(ITargetable target)
        {
            if (target != null)
            {
                Target = target;
                CreateBits();
            }
        }

        public override SimpleAction Copy()
        {
            LowSweep ret = new LowSweep(Weapon, Token, skillObj);
            return ret;
        }
        public override bool isInputComplete => (Target != null);
        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
}

    private class LowSweepSlowDebuff : Buff
    {
        public GameObject Icon { get; }
        public override bool IsBuff => false;

        private readonly float slowPercent;
        private int roundsRemaining;
        private Actor afflictedCharacter;

        public LowSweepSlowDebuff(float slowPercent, int duration)
        {
            Name = "Slow";
            this.slowPercent = slowPercent;
            roundsRemaining = duration;
        }

        public override void OnApply(Actor c)
        {
            afflictedCharacter = c;
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
        }

        public override bool isType(BuffType t)
        {
            return t == BuffType.MoveSpeedPercent;
        }

        public override float getModifierOfType(BuffType t)
        {
            return t == BuffType.MoveSpeedPercent ? slowPercent : 0f;
        }

        public override void OnTrigger()
        {
        }

        public override void OnRemove()
        {
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
        }

        private void DurationTickDown()
        {
            roundsRemaining--;
            if (roundsRemaining <= 0)
            {
                OnRemove();
            }
        }
    }
}


