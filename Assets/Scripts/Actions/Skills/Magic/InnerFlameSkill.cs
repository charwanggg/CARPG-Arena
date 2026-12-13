using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InnerFlameSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] private AnimationClip animClip;
    [SerializeField] private SkillData skillData;
    [SerializeField] private ParticleSystem burnParticles;
    [SerializeField] private BuffVFX buffVFX;
    public SkillData Data => skillData;

    public string SkillName => skillData.DisplayName;

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new InnerFlame(weapon, this);
    }

    private class InnerFlame : BuffSkillAction<InnerFlameBuff>, SingleTarget
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private const int ActionCost = 2;
        private const int StaminaCost = 25;
        private const int Duration = 3;
        private const float BurnMaxHealthDamage = 0.06f;
        private const float InitialDamageBonus = 0.2f;
        private const float DamageBonusIncrease = 0.2f;

        private readonly InnerFlameSkill skillObj;
        private readonly List<IActionBit> bits = new List<IActionBit>();

        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: ActionCost, stm: StaminaCost);
        public override bool IsAttack => false;
        public override int TargetRange => Weapon.Range;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        public TargetType TargetType => global::TargetType.AllyAndSelf;
        public override bool isInputComplete => Target != null;
        public override List<IActionBit> Bits => bits;

        public override string Description => SkillData.ParseDescriptionAction(this, skillObj.skillData);

        internal InnerFlame(IWeapon weapon, InnerFlameSkill skill)
        {
            Weapon = weapon;
            Owner = weapon.Owner;
            ActionUser = weapon.Owner;
            skillObj = skill;
            SourceSkill = skill;
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target is Actor actor && actor.TeamID == ActionUser.TeamID
                ? target
                : null;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                if (skillObj.animClip != null)
                {
                    ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                }

                yield return new WaitForSeconds(0.75f);

                if (Target is Actor target
                    && target.TeamID == ActionUser.TeamID
                    && BattleField.InRange(TargetRange, ActionUser.BoardPosition, target.BoardPosition))
                {
                    BuffVFX bvfx = Instantiate(skillObj.buffVFX, target.CharAnimator.Animator.transform);
                    bvfx.transform.localPosition = new Vector3(0, 1.2f, 0);
                    ParticleSystem burnVFX = Instantiate(skillObj.burnParticles, target.CharAnimator.Animator.transform);
                    bvfx.transform.localPosition = new Vector3(0, 1.2f, 0);
                    Buff innerflame = new InnerFlameBuff(
                        BurnMaxHealthDamage,
                        InitialDamageBonus,
                        DamageBonusIncrease,
                        Duration, burnVFX);
                    bvfx.SubscribeToBuff(innerflame);
                    target.ReceiveBuff(innerflame);
                }

                yield return new WaitForSeconds(0.3f);
            }
        }

        public override SimpleAction Copy()
        {
            InnerFlame copy = new InnerFlame(Weapon, skillObj);
            copy.TargetTargetable(Target);
            return copy;
        }

        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
    }
}

public class InnerFlameBuff : Buff, EventOnActor
{
    public override bool IsUnique => true;
    private readonly float maxHealthDamage;
    private readonly float damageBonusIncrease;
    private float damageBonus;
    internal float MaxHealthDamage => maxHealthDamage;
    internal float DamageBonusIncrease => damageBonusIncrease;
    private Action triggerHandler;
    private Action bonusIncreaseHandler;

    public override bool IsBuff => true;
    public Actor ActionUser => AfflictedCharacter;
    private ParticleSystem BurnVFX;

    public InnerFlameBuff(
        float maxHPDamage,
        float initialDamageBonus,
        float bonusIncrease,
        int duration,
        ParticleSystem burn = null)
    {
        Name = "Inner Flame";
        maxHealthDamage = maxHPDamage;
        damageBonus = initialDamageBonus;
        damageBonusIncrease = bonusIncrease;
        Duration = BattleDuration.Rounds(duration);
        BurnVFX = burn;
    }

    public override bool isType(BuffType type)
    {
        return type == BuffType.DamageBonus;
    }

    public override float getModifierOfType(BuffType type)
    {
        return type == BuffType.DamageBonus ? damageBonus : 0f;
    }

    public override void OnApply(Actor character)
    {
        AfflictedCharacter = character;

        triggerHandler = () => DuelManager.Instance.AddRoundEndResolvable(this);
        bonusIncreaseHandler = () => damageBonus += damageBonusIncrease;

        DuelManager.Instance.OnRoundEnd += triggerHandler;
        DuelManager.Instance.OnRoundEnd += bonusIncreaseHandler;
    }

    public override void OnRemove()
    {
        DuelManager.Instance.OnRoundEnd -= triggerHandler;
        DuelManager.Instance.OnRoundEnd -= bonusIncreaseHandler;
        GameObject.Destroy(BurnVFX.gameObject);
    }

    public IEnumerator ResolveCoroutine
    {
        get
        {
            yield return new WaitForSeconds(0.5f);
            BurnVFX.transform.position = AfflictedCharacter.GetModelCenter();
            BurnVFX.Play();
            AfflictedCharacter.TakeFinalDamage((int)(maxHealthDamage * AfflictedCharacter.MaxHP));
            yield return new WaitForSeconds(0.5f);
        }
    }
}
