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

    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new Headbutt(weaponObj, SkillToken, this);
    }

    private class Headbutt : SimpleAction, SingleTarget
    {
        private HeadbuttSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 1;
        public override int STMCost => 20;
        private float damage => Target != null ? Target.MaxHP * 0.1f : 0f;
        public override int TargetRange => 1;
        public override bool IsAttack => true;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public override IActor Actor { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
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
                Damage = damage,
                Range = TargetRange,
                Target = Target
            };
            _bits.Add(hb);
        }
        internal Headbutt(IWeapon wObj, GameObject t, HeadbuttSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));
                yield return new WaitForSeconds(0.8f);

                string info = "";
                IActionBit bit = Bits.ElementAt(0);
                ((SingleTargetHit)bit).Damage = damage;
                bit.Resolve(out info);

                if (info == "hit")
                {
                    weaponObj.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                    if (Target is Hero targetHero)
                    {
                        targetHero.Stun(2);
                        targetHero.ReceiveBuff(new DazedBuff());
                    }
                    if (Actor is Hero actorHero)
                    {
                        actorHero.Stun(2);
                        actorHero.ReceiveBuff(new DazedBuff());
                    }
                }
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            if (target is IActor targetCharacter && targetCharacter.TeamID != Actor.TeamID
                && BattleField.InStepRange(1, Actor.ghost.BoardPosition, target.BoardPosition))
            {
                Target = target;
                CreateBits();
            }
        }

        public override SimpleAction Copy()
        {
            Headbutt ret = new Headbutt(weaponObj, Token, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public override bool isInputComplete => (Target != null);
        public override void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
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

        private IActor afflictedCharacter;

        public override void OnApply(IActor c)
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

