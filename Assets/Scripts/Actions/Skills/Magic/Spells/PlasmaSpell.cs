using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class PlasmaSpell : MonoBehaviour, ISpellObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject ProjectilePrefab;
    [SerializeField] public GameObject SkillToken;

    public string SkillName => "Plasma";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new Plasma(weapon, this);
    }

    private class Plasma : SpellAction, SingleTarget
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private const float BulletSpeed = 20f;
        private readonly PlasmaSpell skillObj;
        private List<IActionBit> bits;

        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: Weapon.xA, stm: 15);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }

        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Basic Spell: Perform a Basic Attack with Spell Charge.");
                desc.AppendLine("Spell Charge - Plasma: This hit gains 15% True Strike.");
                return desc.ToString();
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

        internal Plasma(IWeapon weapon, PlasmaSpell skillObj)
        {
            ActionUser = weapon.Owner;
            Weapon = weapon;
            Owner = weapon.Owner;
            this.skillObj = skillObj;
            SourceSkill = skillObj;
        }

        public override float Damage(int ind = 0)
        {
            return ind == 0 ? Weapon.AD : 0f;
        }

        private void CreateBits()
        {
            bits = new List<IActionBit>
            {
                new SingleTargetHit
                {
                    ActionUser = ActionUser,
                    Weapon = Weapon,
                    Damage = Damage(),
                    Range = TargetRange,
                    Target = Target
                }
            };
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ApplySpellChargeEffect();
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);

                SingleTargetHit hit = (SingleTargetHit)Bits[0];
                Transform targetTransform = hit.Target.ObjectTransform;
                ActionUser.FaceTransform(targetTransform);

                yield return new WaitForSeconds(0.4f);

                Vector3 start = ActionUser.GetProjectileSpawnPoint(targetTransform.position);
                Vector3 end = targetTransform.position;
                end.y = start.y;

                GameObject bullet = Instantiate(skillObj.ProjectilePrefab);
                bullet.transform.position = start;

                Vector3 direction = (end - start).normalized;
                bullet.transform.forward = direction;

                float distance = Vector3.Distance(start, end);
                float traveled = 0f;
                while (traveled < distance)
                {
                    float step = BulletSpeed * Time.deltaTime;
                    bullet.transform.position += direction * step;
                    traveled += step;
                    yield return null;
                }

                bullet.transform.position = end;
                hit.Resolve(out _);
                Destroy(bullet);

                yield return new WaitForSeconds(0.5f);
            }
        }

        public override void ApplySpellChargeEffect()
        {
            ActionUser.ReceiveBuff(new PlasmaTrueStrikeBuff());
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public override SimpleAction Copy()
        {
            return new Plasma(Weapon, skillObj);
        }

        public override bool isInputComplete => Target != null;

        public override IInputHandler GetInputHandler()
        {
            return new SpellInput(this);
        }
    }
}

public class PlasmaTrueStrikeBuff : Buff
{
    private const float TrueStrikeBonus = 0.15f;
    private Actor buffedCharacter;
    private Action<IHitBit> beforeHitHandler;

    public PlasmaTrueStrikeBuff()
    {
        Name = "Plasma";
    }

    public override void OnApply(Actor character)
    {
        buffedCharacter = character;
        AfflictedCharacter = character;
        beforeHitHandler = ApplyTrueStrike;
        buffedCharacter.OnBeforeHit += beforeHitHandler;
    }

    private void ApplyTrueStrike(IHitBit hit)
    {
        hit.TrueStrike += TrueStrikeBonus;
        buffedCharacter.RemoveBuff(this);
    }

    public override void OnRemove()
    {
        if (buffedCharacter != null)
        {
            buffedCharacter.OnBeforeHit -= beforeHitHandler;
        }
    }
}
