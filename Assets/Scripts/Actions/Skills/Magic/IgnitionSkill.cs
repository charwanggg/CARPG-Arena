using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class IgnitionSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] private AnimationClip animClip;
    [SerializeField] private GameObject SkillToken;
    [SerializeField, Min(0f)] private float TimeBetweenHits = 0.15f;

    public string SkillName => "Ignition";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new Ignition(weapon, this);
    }

    private class Ignition : WeaponAction, SingleTarget, IDamaging
    {
        private const int IgnitionActionCost = 4;
        private const int IgnitionStaminaCost = 25;
        private const int HitCount = 4;
        private const float AttackMultiplierPerHit = 0.5f;
        private const float BurnMaxHealthDamagePerStack = 0.03f;
        private const int BurnDuration = 3;

        private readonly IgnitionSkill skillObj;
        private List<IActionBit> bits;

        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: IgnitionActionCost, stm: IgnitionStaminaCost);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public float Damage(int ind = 0) => ind == 0 ? Weapon.ATK * AttackMultiplierPerHit : 0f;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        public override bool isInputComplete => Target != null;

        public override string Description
        {
            get
            {
                StringBuilder description = new StringBuilder();
                description.AppendLine("Hit a target 4 times for 50% ATK per hit.");
                description.AppendLine("Each hit applies a stacking Burn that deals 3% Max HP damage every round for 3 rounds.");
                return description.ToString();
            }
        }

        public override List<IActionBit> Bits
        {
            get
            {
                if (bits == null)
                {
                    CreateBits();
                }
                return bits;
            }
        }

        internal Ignition(IWeapon weapon, IgnitionSkill skill)
        {
            Weapon = weapon;
            Owner = weapon.Owner;
            ActionUser = weapon.Owner;
            skillObj = skill;
        }

        private void CreateBits()
        {
            bits = new List<IActionBit>(HitCount);
            for (int i = 0; i < HitCount; i++)
            {
                bits.Add(new SingleTargetHit
                {
                    ActionUser = ActionUser,
                    Weapon = Weapon,
                    Damage = Damage(),
                    Range = TargetRange,
                    Target = Target,
                });
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.FaceTransform(Target.ObjectTransform);
                if (skillObj.animClip != null)
                {
                    ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                }

                yield return new WaitForSeconds(0.25f);

                for (int i = 0; i < Bits.Count; i++)
                {
                    string info;
                    Bits[i].Resolve(out info);

                    if (info == "hit")
                    {
                        Weapon.TriggerHitVFX(Target.GetModelCenter());
                        if (Target is Actor targetActor)
                        {
                            targetActor.ReceiveBuff(new IgnitionBurn(
                                BurnMaxHealthDamagePerStack,
                                BurnDuration));
                        }
                    }

                    if (i < Bits.Count - 1 && skillObj.TimeBetweenHits > 0f)
                    {
                        yield return new WaitForSeconds(skillObj.TimeBetweenHits);
                    }
                }

                yield return new WaitForSeconds(0.3f);
            }
        }

        public override SimpleAction Copy()
        {
            Ignition copy = new Ignition(Weapon, skillObj);
            if (Target != null)
            {
                copy.TargetTargetable(Target);
            }
            return copy;
        }

        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
    }
}

public class IgnitionBurn : Buff, EventOnActor
{
    public override bool IsUnique => true;
    private readonly float maxHealthDamage;
    private int roundsRemaining;
    private Action durationHandler;
    private Action triggerHandler;

    public override bool IsBuff => false;
    public Actor ActionUser => AfflictedCharacter;

    public IgnitionBurn(float maxHPDamage, int duration)
    {
        Name = "Burn";
        maxHealthDamage = maxHPDamage;
        roundsRemaining = duration;
    }

    public override void OnApply(Actor character)
    {
        AfflictedCharacter = character;

        triggerHandler = () => DuelManager.Instance.AddRoundEndResolvable(this);
        durationHandler = () =>
        {
            roundsRemaining--;
            if (roundsRemaining <= 0)
            {
                AfflictedCharacter.RemoveBuff(this);
            }
        };

        DuelManager.Instance.OnRoundEnd += triggerHandler;
        DuelManager.Instance.OnRoundEnd += durationHandler;
    }

    public override void OnRemove()
    {
        DuelManager.Instance.OnRoundEnd -= triggerHandler;
        DuelManager.Instance.OnRoundEnd -= durationHandler;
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
