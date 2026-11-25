using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class WyrmwindSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] private AnimationClip animClip;
    [SerializeField] private GameObject skillToken;
    [SerializeField] private ParticleSystem wyrmwindParticles;

    public string SkillName => "Wyrmwind";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new Wyrmwind(weapon, this);
    }

    private class Wyrmwind : SkillAction, AxialAiming, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => AxialDirectionCodec.Instance;
        private const int StaminaCost = 25;
        private const int PushDistance = 2;
        private const float PushStepDuration = 0.12f;

        private readonly WyrmwindSkill skillObj;
        private List<IActionBit> bits;
        private Vector2Int targetDirection;
        public Vector2Int SelectedDirection => targetDirection;
        public Vector2Int origin;
        private Vector2Int? originOverride;

        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.skillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: Weapon.xA, stm: StaminaCost);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range * 2;
        public override Actor ActionUser { get; }
        public override bool isInputComplete => targetDirection != Vector2Int.zero;
        internal Vector2Int Origin => origin;

        public float Damage(int ind = 0) => ind == 0 ? Weapon.AD : 0f;

        public override string Description
        {
            get
            {
                StringBuilder description = new StringBuilder();
                description.AppendLine(
                    "Fire a concentrated blast of wind in a 2x Attack Range Line, dealing 100% AD.");
                description.AppendLine("All targets hit are pushed 2 spaces.");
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

        internal Wyrmwind(IWeapon weapon, WyrmwindSkill skill)
        {
            Weapon = weapon;
            Owner = weapon.Owner;
            ActionUser = weapon.Owner;
            skillObj = skill;
            SourceSkill = skill;
        }

        public void CreateBits()
        {
            bits = new List<IActionBit>();
            origin = originOverride ?? ActionUser.ghost.BoardPosition;

            AOEHit hit = new AOEHit
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = Damage(),
            };
            bits.Add(hit);

            if (targetDirection == Vector2Int.zero)
            {
                return;
            }

            for (int distance = 1; distance <= TargetRange; distance++)
            {
                Vector2Int boardPosition = origin + targetDirection * distance;
                if (!BattleField.Instance.WithinBounds(boardPosition))
                {
                    break;
                }

                hit.AddSpace(boardPosition);
            }
        }

        public void TargetDirection(Vector2Int direction)
        {
            targetDirection = direction;
            CreateBits();
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.FaceDirection(targetDirection);
                if (skillObj.animClip != null)
                {
                    ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                }

                yield return new WaitForSeconds(0.4f);
                skillObj.wyrmwindParticles.transform.rotation = Quaternion.LookRotation(BattleField.Instance.BoardToWorldDirection(targetDirection));
                skillObj.wyrmwindParticles.transform.position = ActionUser.GetModelCenter();
                skillObj.wyrmwindParticles.Play();

                AOEHit hit = (AOEHit)Bits[0];
                List<ITargetable> hitTargets = new List<ITargetable>();

                foreach (Vector2Int boardPosition in hit.TargetSpaces)
                {
                    Space space = BattleField.Instance.SpaceAt(boardPosition);
                    ITargetable target = space.onThisSpace as ITargetable;

                    hit.HitOn(boardPosition, out string info, false);
                    if (info == "hit" && target != null)
                    {
                        hitTargets.Add(target);
                    }
                }

                // Push the furthest targets first so nearer targets can follow
                // into spaces that were vacated by the same blast.
                for (int i = hitTargets.Count - 1; i >= 0; i--)
                {
                    yield return PushTarget(hitTargets[i]);
                }

                yield return new WaitForSeconds(0.25f);
            }
        }

        private IEnumerator PushTarget(ITargetable target)
        {
            for (int step = 0; step < PushDistance; step++)
            {
                Vector2Int startPosition = target.BoardPosition;
                Vector2Int destination = startPosition + targetDirection;
                MoveBit move = new MoveBit(target, startPosition, destination);
                move.Resolve(out string info);

                if (info == "fail")
                {
                    yield break;
                }

                Vector3 start = target.ObjectTransform.position;
                Vector3 end = BattleField.Instance.BoardToWorldSpace(destination);
                float elapsed = 0f;

                while (elapsed < PushStepDuration)
                {
                    float time = elapsed / PushStepDuration;
                    target.ObjectTransform.position = Vector3.Lerp(start, end, time);
                    elapsed += Time.deltaTime;
                    yield return null;
                }

                target.ObjectTransform.position = end;
            }
        }

        public void SetOrigin(Vector2Int og)
        {
            originOverride = og;
            origin = og;
            bits = null;
        }

        public override SimpleAction Copy()
        {
            Wyrmwind copy = new Wyrmwind(Weapon, skillObj);
            if (originOverride.HasValue) copy.SetOrigin(originOverride.Value);
            if (targetDirection != Vector2Int.zero)
            {
                copy.TargetDirection(targetDirection);
            }

            return copy;
        }

        public override IInputHandler GetInputHandler()
        {
            return new WyrmwindInput(this);
        }
    }

    private class WyrmwindInput : AxialDirectionInput
    {
        private readonly Wyrmwind skillAction;

        internal WyrmwindInput(Wyrmwind action) : base(action)
        {
            skillAction = action;
        }

        public override void SetController(PlayerController controller)
        {
            pc = controller;

            skillAction.TargetDirection(new Vector2Int(1, 0));
            skillAction.CreateBits();

            AOEHit aoe = (AOEHit) skillAction.Bits[0];
            List<Vector2Int> offsets = new List<Vector2Int>();
            foreach (Vector2Int boardLoc in aoe.TargetSpaces)
            {
                offsets.Add(boardLoc - skillAction.origin);
            }
            pc.Indicators.ShowArea(
                AreaIndicatorId,
                offsets,
                BattleField.Instance.BoardToWorldSpace(skillAction.ActionUser.ghost.BoardPosition));
            AimBasedOnInput(pc.mousePosAction.ReadValue<Vector2>());
        }
    }
}
