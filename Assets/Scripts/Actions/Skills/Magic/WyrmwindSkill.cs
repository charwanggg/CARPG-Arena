using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class WyrmwindSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] private AnimationClip animClip;
    [SerializeField] private GameObject skillToken;

    public string SkillName => "Wyrmwind";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new Wyrmwind(weapon, this);
    }

    private class Wyrmwind : WeaponAction, AxialAiming
    {
        private const int StaminaCost = 25;
        private const int PushDistance = 2;
        private const float PushStepDuration = 0.12f;

        private readonly WyrmwindSkill skillObj;
        private List<IActionBit> bits;
        private Vector2Int targetDirection;
        public Vector2Int origin;

        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.skillToken;
        public override int ActionCost => Weapon.xA;
        public override int STMCost => StaminaCost;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range * 2;
        public override Actor ActionUser { get; }
        public override bool isInputComplete => targetDirection != Vector2Int.zero;
        internal Vector2Int Origin => origin;

        private float Damage => Weapon.AD;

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
        }

        public void CreateBits()
        {
            bits = new List<IActionBit>();
            origin = ActionUser.ghost.BoardPosition;

            AOEHit hit = new AOEHit
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = Damage,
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
                ActionUser.ConsumeSTM(STMCost);
                ActionUser.FaceDirection(targetDirection);
                if (skillObj.animClip != null)
                {
                    ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                }

                yield return new WaitForSeconds(0.5f);

                AOEHit hit = (AOEHit)Bits[0];
                List<ITargetable> hitTargets = new List<ITargetable>();
                ActionUser.HandleOnBeforeHit(hit);

                foreach (Vector2Int boardPosition in hit.TargetSpaces)
                {
                    Space space = BattleField.Instance.SpaceAt(boardPosition);
                    ITargetable target = space.onThisSpace as ITargetable;

                    hit.HitOn(boardPosition, out string info, false);
                    if (info == "hit" && target != null)
                    {
                        hitTargets.Add(target);
                        Weapon.TriggerHitVFX(target.GetModelCenter());
                    }

                    yield return new WaitForSeconds(0.05f);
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

        public override SimpleAction Copy()
        {
            Wyrmwind copy = new Wyrmwind(Weapon, skillObj);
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

            AOEIndicator = (AOEBuilderIndicator) pc.im.GetIndicatorOfType("AOE", IndicatorType.AOEBuilder);
            skillAction.TargetDirection(new Vector2Int(1, 0));
            skillAction.CreateBits();

            AOEIndicator.Reset();
            AOEIndicator.ResetRotation();
            AOEIndicator.Show();
            

            AOEHit aoe = (AOEHit) skillAction.Bits[0];
            foreach (Vector2Int boardLoc in aoe.TargetSpaces)
            {
                AOEIndicator.AddSpace(boardLoc - skillAction.origin);
            }
            AOEIndicator.BuildIndicator();
            AOEIndicator.MoveIndicator(BattleField.Instance.BoardToWorldSpace(skillAction.ActionUser.ghost.BoardPosition));
            AimBasedOnInput(pc.mousePosAction.ReadValue<Vector2>());
            AimBasedOnInput(pc.mousePosAction.ReadValue<Vector2>());
        }

        // protected override void AimBasedOnInput(Vector2 position)
        // {
        //     Vector3 playerPosition = pc.AssignedCharacter.ghost.transform.position;
        //     currDirection = pc.RayCastAxialDirection(position, playerPosition);
        //     skillAction.TargetDirection(currDirection);

        //     AOEIndicator.Reset();
        //     AOEIndicator.ResetRotation();
        //     foreach (Vector2Int boardPosition in ((AOEHit)skillAction.Bits[0]).TargetSpaces)
        //     {
        //         AOEIndicator.AddSpace(boardPosition - skillAction.Origin);
        //     }

        //     AOEIndicator.BuildIndicator();
        //     AOEIndicator.MoveIndicator(BattleField.Instance.BoardToWorldSpace(skillAction.Origin));
        // }
    }
}
