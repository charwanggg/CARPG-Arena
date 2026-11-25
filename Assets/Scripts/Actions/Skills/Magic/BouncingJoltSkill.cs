using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BouncingJoltSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] private AnimationClip animClip;
    [SerializeField] private GameObject lightningBallPrefab;
    [SerializeField] private GameObject skillToken;

    public string SkillName => "Bouncing Jolt";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new BouncingJolt(weapon, this);
    }

    private class BouncingJolt : SkillAction, SingleTarget, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private const int BounceRange = 2;
        private const float LightningBallSpeed = 16f;
        private readonly BouncingJoltSkill skillObj;
        private List<IActionBit> bits;

        public override string ActionName => skillObj.SkillName;
        public override string Description =>
            "Shock a target, then the closest other enemy within 2 spaces of it. " +
            "Ties go to the enemy with the lowest HP. A dodge stops the bounce.";
        public override GameObject Token => skillObj.skillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 10);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public override Actor ActionUser { get; }
        public override bool isInputComplete => Target != null;
        public ITargetable Target { get; private set; }
        public float Damage(int ind = 0)
        {
            switch (ind)
            {
                case 0: return 0.5f * Weapon.ATK;
                case 1: return 0.7f * Weapon.ATK;
                default: return 0f;
            }
        }

        public override List<IActionBit> Bits
        {
            get
            {
                if (bits == null) CreateBits();
                return bits;
            }
        }

        internal BouncingJolt(IWeapon weapon, BouncingJoltSkill skillObj)
        {
            Weapon = weapon;
            Owner = weapon.Owner;
            ActionUser = weapon.Owner;
            this.skillObj = skillObj;
            SourceSkill = skillObj;
        }

        private void CreateBits()
        {
            bits = new List<IActionBit>(2);
            if (Target == null) return;

            bits.Add(new SingleTargetHit
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = Damage(0),
                Range = TargetRange,
                Target = Target
            });

            Actor secondTarget = null;
            int closestDistance = BounceRange + 1;
            foreach (Actor candidate in DuelManager.Instance.TurnActors)
            {
                if (candidate == null || candidate.IsDead || candidate == Target ||
                    candidate.TeamID == ActionUser.TeamID) continue;

                int distance = BattleField.Distance(Target.BoardPosition, candidate.BoardPosition);
                if (distance > BounceRange) continue;

                if (distance < closestDistance ||
                    (distance == closestDistance && (secondTarget == null || candidate.HP < secondTarget.HP)))
                {
                    secondTarget = candidate;
                    closestDistance = distance;
                }
            }

            if (secondTarget == null) return;

            bits.Add(new SingleTargetHit
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = Damage(1),
                // SingleTargetHit measures range from the caster. The bounce may
                // travel two spaces beyond the primary target's weapon range.
                Range = TargetRange + BounceRange,
                Target = secondTarget
            });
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
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                ActionUser.FaceTransform(Target.ObjectTransform);
                yield return new WaitForSeconds(0.25f);

                SingleTargetHit firstHit = (SingleTargetHit)Bits[0];
                GameObject lightningBall = Instantiate(skillObj.lightningBallPrefab);
                Vector3 start = ActionUser.GetModelCenter();
                Vector3 firstEnd = firstHit.Target.GetModelCenter();
                yield return TravelArc(lightningBall.transform, start, firstEnd);

                firstHit.Resolve(out string info);
                if (info == "dodge" || Bits.Count < 2)
                {
                    Destroy(lightningBall);
                    yield break;
                }

                SingleTargetHit secondHit = (SingleTargetHit)Bits[1];
                int dist = BattleField.Instance.DistanceBetween(
                    firstHit.Target,
                    secondHit.Target
                );
                if (dist > BounceRange)
                {
                    Destroy(lightningBall);
                    yield break;
                }

                Vector3 bounceStart = firstHit.Target.GetModelCenter();
                Vector3 secondEnd = secondHit.Target.GetModelCenter();
                yield return TravelArc(lightningBall.transform, bounceStart, secondEnd);
                secondHit.Resolve(out info);
                Destroy(lightningBall);
            }
        }

        private static IEnumerator TravelArc(Transform ball, Vector3 start, Vector3 end)
        {
            Vector3 chord = end - start;
            float distance = chord.magnitude;
            if (distance < 0.001f)
            {
                ball.position = end;
                yield break;
            }

            Vector3 along = chord / distance;
            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, along).normalized;
            if (up.sqrMagnitude < 0.001f) up = Vector3.forward;

            float radius = distance * 0.5f;
            Vector3 center = (start + end) * 0.5f;
            float duration = Mathf.Max(0.2f, Mathf.PI * radius / LightningBallSpeed);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float angle = Mathf.PI * Mathf.Clamp01(elapsed / duration);
                ball.position = center - along * (radius * Mathf.Cos(angle))
                    + up * (radius * Mathf.Sin(angle));
                Vector3 tangent = along * Mathf.Sin(angle) + up * Mathf.Cos(angle);
                elapsed += Time.deltaTime;
                yield return null;
            }

            ball.position = end;
        }

        public override SimpleAction Copy()
        {
            BouncingJolt copy = new BouncingJolt(Weapon, skillObj);
            if (Target != null) copy.TargetTargetable(Target);
            return copy;
        }

        public override IInputHandler GetInputHandler()
        {
            return new BouncingJoltInput(this);
        }
    }

    private class BouncingJoltInput : SingleTargetInput
    {
        private const string BounceAreaIndicatorId = "BouncingJoltArea";

        internal BouncingJoltInput(SingleTarget action) : base(action) { }

        public override void SetController(PlayerController controller)
        {
            base.SetController(controller);
            UpdateBounceArea();
        }

        public override void OnMouseMove(Vector2 position)
        {
            base.OnMouseMove(position);
            UpdateBounceArea();
        }

        private void UpdateBounceArea()
        {
            if (currentTarget == null)
            {
                pc.Indicators.Hide(BounceAreaIndicatorId);
                return;
            }

            pc.Indicators.ShowAreaRadius(
                BounceAreaIndicatorId,
                2,
                BattleField.Instance.BoardToWorldSpace(currentTarget.BoardPosition));
        }

        public override void HideIndicators()
        {
            base.HideIndicators();
            pc?.Indicators.Hide(BounceAreaIndicatorId);
        }
    }
}
