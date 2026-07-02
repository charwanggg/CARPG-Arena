using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class HeadbuttSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Headbutt";

    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new Headbutt(Weapon, this);
    }

    private class Headbutt : WeaponAction, SingleTarget
    {
        private HeadbuttSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 1;
        public override int STMCost => 20;
        public override bool IsAttack => true;
        public override int TargetRange => 1;
        private float damage => Target != null ? Target.MaxHP * 0.1f : 0f;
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
        internal Headbutt(IWeapon wObj, HeadbuttSkill skObj)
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
                ActionUser.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, Weapon));
                yield return new WaitForSeconds(0.8f);

                string info = "";
                IActionBit bit = Bits.ElementAt(0);
                ((SingleTargetHit)bit).Damage = damage;
                bit.Resolve(out info);

                if (info == "hit")
                {
                    Weapon.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                    if (Target is Hero targetHero)
                    {
                        targetHero.Stun(2);
                        targetHero.ReceiveBuff(new DazedBuff());
                    }
                    if (ActionUser is Hero actorHero)
                    {
                        actorHero.Stun(2);
                        actorHero.ReceiveBuff(new DazedBuff());
                    }
                }
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            if (target is Actor targetCharacter && targetCharacter.TeamID != ActionUser.TeamID
                && BattleField.InStepRange(1, ActionUser.ghost.BoardPosition, target.BoardPosition))
            {
                Target = target;
                CreateBits();
            }
        }

        public override SimpleAction Copy()
        {
            Headbutt ret = new Headbutt(Weapon, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public override bool isInputComplete => (Target != null);
public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
    }

    private class DazedBuff : Buff
    {
        public override bool IsBuff => false;
        public override bool isType(BuffType t) => t == BuffType.Dazed;
        public override float getModifierOfType(BuffType t) => 0f;

        private Actor afflictedCharacter;

        public DazedBuff()
        {
            Name = "Dazed";
        }

        public override void OnApply(Actor c)
        {
            afflictedCharacter = c;
            DuelManager.Instance.OnRoundEnd += OnRoundEnd;
        }

        public override void OnRemove()
        {
            DuelManager.Instance.OnRoundEnd -= OnRoundEnd;
            afflictedCharacter = null;
        }

        private void OnRoundEnd()
        {
            afflictedCharacter?.RemoveBuff(this);
        }
    }
}


