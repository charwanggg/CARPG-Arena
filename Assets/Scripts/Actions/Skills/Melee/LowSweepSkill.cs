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
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new LowSweep(weaponObj, SkillToken, this);
    }

    private class LowSweep : IAction, SingleTarget
    {
        private LowSweepSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 2;
        public int STMCost => 20;
        private float damage => weaponObj.ATK * 1.3f;
        public int TargetRange => weaponObj.Range;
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
            SingleTargetHit hb = new SingleTargetHit()
            {
                Actor = Actor,
                Damage = damage,
                Range = new Vector2Int(TargetRange, TargetRange),
                Target = Target
            };
            _bits.Add(hb);
        }
        internal LowSweep(IWeapon wObj, GameObject t, LowSweepSkill skObj)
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
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));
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
                    weaponObj.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                    if (Target is ICharacter targetChar)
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

        public IAction Copy()
        {
            LowSweep ret = new LowSweep(weaponObj, Token, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public bool isInputComplete => (Target != null);
        public IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTarget(this);
        }
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }

    private class LowSweepSlowDebuff : Buff
    {
        public GameObject Icon { get; }
        public override bool IsBuff => false;

        private readonly float slowPercent;
        private int roundsRemaining;
        private ICharacter afflictedCharacter;

        public LowSweepSlowDebuff(float slowPercent, int duration)
        {
            this.slowPercent = slowPercent;
            roundsRemaining = duration;
        }

        public override void OnApply(ICharacter c)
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
