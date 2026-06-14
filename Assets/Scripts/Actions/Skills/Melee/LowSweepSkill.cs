using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class LowSweepSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Low Sweep";
    public float stacks { get; private set; }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new LowSweep(Weapon, SkillToken, this);
    }

    private class LowSweep : WeaponAction, SingleTarget
    {
        private LowSweepSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 2;
        public override int STMCost => 20;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        private float damage => Weapon.ATK * 1.3f;
        public override IActor Actor { get; }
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
                Actor = Actor,
                Weapon = Weapon,
                Damage = damage,
                Range = TargetRange,
                Target = Target
            };
            _bits.Add(hb);
        }
        internal LowSweep(IWeapon wObj, GameObject t, LowSweepSkill skObj)
        {
            Actor = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, Weapon));
                yield return new WaitForSeconds(0.8f);

                skillObj.SlashVFX.enabled = true;
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                string info = "";
                IActionBit bit = Bits.ElementAt(0);
                ((SingleTargetHit)bit).Damage = damage;
                bit.Resolve(out info);

                if (info == "hit")
                {
                    Weapon.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                    if (Target is IActor targetChar)
                    {
                        targetChar.ReceiveBuff(new LowSweepSlowDebuff(-0.5f, 1));
                        DuelManager.Instance.Delay(targetChar, 1);
                    }
                }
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
            ret.TargetTargetable(Target);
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
        private IActor afflictedCharacter;

        public LowSweepSlowDebuff(float slowPercent, int duration)
        {
            Name = "Slow";
            this.slowPercent = slowPercent;
            roundsRemaining = duration;
        }

        public override void OnApply(IActor c)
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
            if (afflictedCharacter != null)
            {
                afflictedCharacter.RemoveBuff(this);
            }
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

