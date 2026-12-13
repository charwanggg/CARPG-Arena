using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.VFX;

public class StunningStrikeSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public BuffVFX buffVFX;
    [SerializeField] public GameObject SkillToken;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    public string SkillName => skillData.DisplayName;
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new StunningStrike(Weapon, SkillToken, this);
    }

    private class StunningStrike : BuffSkillAction<StunningStrikeBuff>, EndsTurn
    {
        public override IChoiceCodec ChoiceCodec => NoChoiceCodec.Instance;
        private StunningStrikeSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 20);
        public override bool IsAttack => false;
        public override int TargetRange => 0;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        public override Actor ActionUser { get; }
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
        }
        internal StunningStrike(IWeapon wObj, GameObject t, StunningStrikeSkill skObj)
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
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);

                yield return new WaitForSeconds(0.25f);

                BuffVFX buff = Instantiate(skillObj.buffVFX, ActionUser.CharAnimator.Animator.transform);
                buff.transform.localPosition = new Vector3(0, 1.4f, 0);
                StunningStrikeBuff b = new StunningStrikeBuff(3, 10);
                b.SetHitVFX(skillObj.HitVFX);
                ActionUser.ReceiveBuff(b);
                buff.SubscribeToBuff(b);

                yield return new WaitForSeconds(0.3f);
                // yield return new WaitForSeconds(1f);
                // skillObj.SlashVFX.Stop();
                // skillObj.HitVFX.Stop();
            }
        }

        public override SimpleAction Copy()
        {
            StunningStrike ret = new StunningStrike(Weapon, Token, skillObj);
            return ret;
        }
        public override bool isInputComplete => true;
        public override IInputHandler GetInputHandler()
        {
            return new ConfirmInput(this);
        }
}

    private class StunningStrikeBuff : Buff
    {
        public override bool IsUnique => true;
        public GameObject Icon { get; }
        public override bool isType(BuffType t)
        {
            return false;
        }
        public override float getModifierOfType(BuffType t)
        {
            return 0f;
        }
        public override bool IsBuff => true;
        private int stunAmount;
        private Actor buffedCharacter;
        private System.Action<IHitBit, ITargetable> OnTriggerEffect;
        private System.Action<IHitBit> OnBeforeHitEffect;
        private System.Action<IHitBit> OnHitFailedEffect;
        private int bonusDamage;
        public StunningStrikeBuff(int stunA, int bonusDmg)
        {
            Duration = BattleDuration.Turns(2);
            Name = "Stunning Strike";
            stunAmount = stunA;
            bonusDamage = bonusDmg;
        }
        private VisualEffect stunhitVFX;
        public void SetHitVFX(VisualEffect vfx)
        {
            stunhitVFX = vfx;
        }
        public override void OnApply(Actor c)
        {
            buffedCharacter = c;
            OnTriggerEffect = (hit, t) => 
            {
                Debug.Log("HERE");
                DuelManager.Instance.TimePulse(0.02f, 0.7f, 0.0f);
                Instantiate(stunhitVFX, t.GetModelCenter(), Quaternion.identity);
                DuelManager.Instance.DispatchCoroutine(DelayedStunAndDamage(t));
                c.OnHit -= OnTriggerEffect;
                c.OnHit -= OnTriggerEffect;
            };

            OnHitFailedEffect = (hit) =>
            {
                c.OnHitFailed -= OnHitFailedEffect;
                c.OnHit -= OnTriggerEffect;
            };           

            OnBeforeHitEffect = (hit) =>
            {
                Debug.Log("Before da hit");
                hit.SetEnableHitVFX(false);
                c.OnHit += OnTriggerEffect;
                c.OnHitFailed += OnHitFailedEffect;
                c.RemoveBuff(this);
            };           

            c.OnBeforeHit += OnBeforeHitEffect;
        }

        private IEnumerator DelayedStunAndDamage(ITargetable t)
        {
            yield return new WaitForSecondsRealtime(0.7f);
            DuelManager.Instance.InvokeCameraShake(true);
            if (t is Actor actor)
            {
                actor.Stun(stunAmount);
                actor.TakeDamageMitigated(bonusDamage);
            }
            yield return new WaitForSecondsRealtime(0.2f);
            DuelManager.Instance.InvokeCameraShake(false);
        }

        public override void OnRemove()
        {
            if (buffedCharacter != null)
            {
                buffedCharacter.OnBeforeHit -= OnBeforeHitEffect;
            }
        }
    }
}


