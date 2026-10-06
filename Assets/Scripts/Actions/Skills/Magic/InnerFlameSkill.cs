using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class InnerFlameSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] private AnimationClip animClip;
    [SerializeField] private GameObject skillToken;

    public string SkillName => "Inner Flame";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new InnerFlame(weapon, this);
    }

    private class InnerFlame : WeaponAction, SingleTarget
    {
        private const int ActionCost = 2;
        private const int StaminaCost = 25;
        private const int Duration = 3;
        private const float BurnMaxHealthDamage = 0.06f;
        private const float InitialDamageBonus = 0.2f;
        private const float DamageBonusIncrease = 0.2f;

        private readonly InnerFlameSkill skillObj;
        private readonly List<IActionBit> bits = new List<IActionBit>();

        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.skillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: ActionCost, stm: StaminaCost);
        public override bool IsAttack => false;
        public override int TargetRange => Weapon.Range;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        public TargetType TargetType => global::TargetType.AllyAndSelf;
        public override bool isInputComplete => Target != null;
        public override List<IActionBit> Bits => bits;

        public override string Description
        {
            get
            {
                StringBuilder description = new StringBuilder();
                description.AppendLine("Target yourself or an ally in range.");
                description.AppendLine("For 3 rounds, they are burned for 6% Max HP at the end of each round and gain 20% Damage Bonus, increased by 20% at the end of each round.");
                return description.ToString();
            }
        }

        internal InnerFlame(IWeapon weapon, InnerFlameSkill skill)
        {
            Weapon = weapon;
            Owner = weapon.Owner;
            ActionUser = weapon.Owner;
            skillObj = skill;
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
                    target.ReceiveBuff(new InnerFlameBuff(
                        BurnMaxHealthDamage,
                        InitialDamageBonus,
                        DamageBonusIncrease,
                        Duration));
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
    private int roundsRemaining;
    private float damageBonus;
    private Action triggerHandler;
    private Action durationHandler;

    public override bool IsBuff => true;
    public Actor ActionUser => AfflictedCharacter;

    public InnerFlameBuff(
        float maxHPDamage,
        float initialDamageBonus,
        float bonusIncrease,
        int duration)
    {
        Name = "Inner Flame";
        maxHealthDamage = maxHPDamage;
        damageBonus = initialDamageBonus;
        damageBonusIncrease = bonusIncrease;
        roundsRemaining = duration;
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
        durationHandler = AdvanceAndExpire;

        DuelManager.Instance.OnRoundEnd += triggerHandler;
        DuelManager.Instance.OnRoundEnd += durationHandler;
    }

    public override void OnRemove()
    {
        DuelManager.Instance.OnRoundEnd -= triggerHandler;
        DuelManager.Instance.OnRoundEnd -= durationHandler;
    }

    private void AdvanceAndExpire()
    {
        damageBonus += damageBonusIncrease;
        roundsRemaining--;

        if (roundsRemaining <= 0)
        {
            AfflictedCharacter.RemoveBuff(this);
        }
    }

    public IEnumerator ResolveCoroutine
    {
        get
        {
            yield return new WaitForSeconds(0.5f);
            AfflictedCharacter.TakeFinalDamage((int)(maxHealthDamage * AfflictedCharacter.MaxHP));
            yield return new WaitForSeconds(0.5f);
        }
    }
}
