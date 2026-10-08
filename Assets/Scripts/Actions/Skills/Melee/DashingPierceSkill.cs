using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class DashingPierceSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public DashParticles dashParticles;
    [SerializeField] private SkillData skillData;
    public string SkillName => skillData.DisplayName;
    public float stacks { get; private set; }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new DashingPierce(Weapon, this);
    }

    private class DashingPierce : WeaponAction, AxialAiming, SpaceTarget, Movement, IDamaging, IActionCandidateSource
    {
        private readonly DashingPierceSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 3, stm: 25);
        public override bool IsAttack => true;
        public override int TargetRange => ActionUser.MoveSpeed * 2;
        public float Damage(int ind = 0) => ind == 0 ? Weapon.ATK + ((Hero)ActionUser).SPD : 0f;
        public override Actor ActionUser { get; }
        private int dashRange;
        private Vector2Int targetDirection;
        private Vector2Int targetSpace;
        private Vector2Int? originOverride;
        private Vector2Int Origin => originOverride ?? ActionUser.ghost.BoardPosition;
        private bool hasTargetSpace;
        private List<Vector2Int> _path;
        public int DashRange => dashRange;
        public Vector2Int Destination => targetSpace;
        public List<Vector2Int> path => _path ?? new List<Vector2Int> { Origin };
        public int spacesLeft
        {
            get
            {
                int used = Mathf.Max(0, (path.Count) - 1);
                return Mathf.Max(0, dashRange - used);
            }
        }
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
        public DashingPierce(IWeapon wObj, DashingPierceSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
            dashRange = ((Hero)ActionUser).MoveSpeed * 2;
            _path = new List<Vector2Int> { ActionUser.BoardPosition };
        }

        private void CreateBits()
        {
            _bits = new List<IActionBit>();

            Vector2Int location = Origin;
            AOEHit hb = new AOEHit()
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = Damage(),
            };
            _bits.Add(hb);

            do
            {
                Vector2Int starting = location;
                location += targetDirection;
                MoveBit moveBit = new MoveBit(ActionUser, starting, location)
                {
                    IsFinalStep = location == targetSpace
                };
                _bits.Add(moveBit);
                hb.AddSpace(location);
            } while (location != targetSpace);
        }

        public void TargetDirection(Vector2Int dir)
        {
            targetDirection = dir;
            _bits = null;
            // CreateBits();
        }

        public bool CanTargetSpace(Vector2Int coords, ActionPlanningContext context)
        {
            Actor actor = context.Actor ?? ActionUser;
            return CanTargetSpace(coords, context.GetPosition(actor));
        }

        private bool CanTargetSpace(Vector2Int coords, Vector2Int origin)
        {
            if (targetDirection == Vector2Int.zero) return false;

            Vector2Int delta = coords - origin;
            int dist = BattleField.Distance(origin, coords);
            return BattleField.Instance.WithinBounds(coords)
                && dist > 0
                && dist <= dashRange
                && delta == targetDirection * dist;
        }

        public void TargetSpace(Vector2Int coords)
        {
            if (!CanTargetSpace(coords, Origin)) return;

            targetSpace = coords;
            hasTargetSpace = true;
            CreateBits();
        }
        public override IEnumerator ResolveCoroutine
        {
            get
            {
                yield return new WaitForSeconds(0.8f);
                Owner.FaceDirection(targetDirection);
                IgnoreUnits buff = new IgnoreUnits();
                ActionUser.ReceiveBuff(buff);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                yield return new WaitForSeconds(0.45f);
            
                // move to destination
                skillObj.dashParticles.StartPlaying(ActionUser.ObjectTransform);
                AOEHit hb = (AOEHit) Bits[0];
                Debug.Log("Movebits" + Bits.Count);
                for (int i = 1; i < Bits.Count; i++)
                {
                    MoveBit moveBit = (MoveBit) Bits[i];
                    string info;

                    Vector2Int startLoc = ActionUser.BoardPosition;
                    Vector3 start = ActionUser.ObjectTransform.position;
                    Vector3 end = BattleField.Instance.BoardToWorldSpace(moveBit.destination);

                    moveBit.Resolve(out info);
                    if (info == "fail")
                    {
                        ActionUser.RemoveBuff(buff);
                        skillObj.dashParticles.StopPlaying();
                        yield break;
                    }

                    float duration = 0.04f;
                    float elapsed = 0f;
                    while (elapsed < duration)
                    {
                        float t = elapsed / duration;
                        ActionUser.ObjectTransform.position = Vector3.Lerp(start, end, t);
                        elapsed += Time.deltaTime;
                        yield return null;
                    }
                    hb.HitOn(startLoc, out info);
                    if (info == "hit")
                    {
                        Weapon.TriggerHitVFX(BattleField.Instance.BoardToWorldSpace(startLoc) + new Vector3(0, 1.4f, 0));
                    }
                    Debug.Log(info + startLoc);
                    ActionUser.ObjectTransform.position = end;
                }
                ActionUser.RemoveBuff(buff);
                skillObj.dashParticles.StopPlaying();
                yield return new WaitForSeconds(1f);
            }
        }

        public IEnumerable<SimpleAction> GenerateCandidates(ActionPlanningContext context)
        {
            Actor actor = context.Actor ?? ActionUser;
            if (actor == null || BattleField.Instance == null) yield break;

            Vector2Int origin = context.GetPosition(actor);
            foreach (Vector2Int direction in BattleField.AxialDirections)
            {
                for (int distance = 1; distance <= DashRange; distance++)
                {
                    Vector2Int destination = origin + direction * distance;
                    DashingPierce candidate = (DashingPierce)ActionCandidateGenerator.CopyForContext(this, context);
                    candidate.TargetDirection(direction);
                    if (!candidate.CanTargetSpace(destination, context)) continue;

                    candidate.TargetSpace(destination);
                    if (candidate.isInputComplete)
                    {
                        yield return candidate;
                    }
                }
            }
        }

        public void SetOrigin(Vector2Int og)
        {
            originOverride = og;
            _path = null;
            _bits = null;
        }

        public override SimpleAction Copy()
        {
            DashingPierce ret = new DashingPierce(Weapon, skillObj);
            if (originOverride.HasValue) ret.SetOrigin(originOverride.Value);
            // ret.TargetDirection(targetDirection);
            // if (hasTargetSpace)
            // {
            //     ret.TargetSpace(targetSpace);
            // }
            return ret;
        }

        public override bool isInputComplete => hasTargetSpace;
        public override IInputHandler GetInputHandler()
        {
            return new DashingPierceInput(this);
        }
}

    private class DashingPierceInput : AxialDirectionInput
    {
        private DashingPierce skillAction;
        private const string DestinationIndicatorId = "Dot";
        private Vector2Int currentDirection = new Vector2Int(1, 0);
        private Vector2Int currentTargetSpace;
        private bool hasCurrentTarget;

        public DashingPierceInput(DashingPierce dp) : base (dp as AxialAiming)
        {
            skillAction = dp;
        }


        public override void SetController(PlayerController c)
        {
            pc = c;
            skillAction.TargetDirection(new Vector2Int(1, 0));

            AimBasedOnInput(pc.mousePosAction.ReadValue<Vector2>());
        }

        public override void OnMouseUp(Vector2 pos)
        {
            AimBasedOnInput(pos);
            if (!hasCurrentTarget) return;

            SimpleAction toAdd = skillAction.Copy();
            ((AxialAiming)toAdd).TargetDirection(currentDirection);
            ((SpaceTarget)toAdd).TargetSpace(currentTargetSpace);
            
            if (toAdd.isInputComplete) pc.AddAction(toAdd);
        }

        public override void OnMouseMove(Vector2 pos)
        {
            AimBasedOnInput(pos);
        }

        public override void HideIndicators()
        {
            base.HideIndicators();
            pc?.Indicators.Hide(DestinationIndicatorId);
        }

        protected new void AimBasedOnInput(Vector2 pos)
        {
            Space hoveredSpace = pc.RaycastSpace(pos);
            Vector2Int origin = skillAction.ActionUser.ghost.BoardPosition;
            hasCurrentTarget = hoveredSpace != null && TryGetDashTarget(hoveredSpace.boardPosition, origin, out currentDirection, out currentTargetSpace);

            if (!hasCurrentTarget)
            {
                Vector2Int projectedDirection = pc.RayCastAxialDirection(pos, pc.AssignedCharacter.ghost.transform.position);
                if (projectedDirection != Vector2Int.zero)
                {
                    currentDirection = projectedDirection;
                }

                int projectedDistance = hoveredSpace != null
                    ? Mathf.Clamp(BattleField.Distance(origin, hoveredSpace.boardPosition), 1, skillAction.DashRange)
                    : skillAction.DashRange;

                hasCurrentTarget = TryProjectDashTarget(origin, currentDirection, projectedDistance, out currentTargetSpace);
            }

            int length = hasCurrentTarget ? BattleField.Distance(origin, currentTargetSpace) : 0;
            DrawDashIndicator(length);

            if (hasCurrentTarget)
            {
                pc.Indicators.ShowPoint(DestinationIndicatorId, currentTargetSpace);
            }
            else
            {
                pc.Indicators.Hide(DestinationIndicatorId);
            }
        }

        private bool TryGetDashTarget(Vector2Int boardPosition, Vector2Int origin, out Vector2Int direction, out Vector2Int targetSpace)
        {
            Vector2Int delta = boardPosition - origin;
            int distance = BattleField.Distance(origin, boardPosition);
            direction = Vector2Int.zero;
            targetSpace = boardPosition;

            if (distance <= 0 || distance > skillAction.DashRange)
            {
                return false;
            }

            foreach (Vector2Int axialDirection in BattleField.AxialDirections)
            {
                if (delta == axialDirection * distance)
                {
                    direction = axialDirection;
                    return true;
                }
            }

            return false;
        }

        private bool TryProjectDashTarget(Vector2Int origin, Vector2Int direction, int distance, out Vector2Int targetSpace)
        {
            targetSpace = origin;
            if (direction == Vector2Int.zero) return false;

            for (int i = Mathf.Min(distance, skillAction.DashRange); i > 0; i--)
            {
                Vector2Int projectedSpace = origin + direction * i;
                if (BattleField.Instance.WithinBounds(projectedSpace))
                {
                    targetSpace = projectedSpace;
                    return true;
                }
            }

            return false;
        }

        private void DrawDashIndicator(int length)
        {
            List<Vector2Int> offsets = new List<Vector2Int>();
            for (int i = 1; i <= length; i++)
            {
                offsets.Add(new Vector2Int(i, 0));
            }

            pc.Indicators.ShowArea(
                AreaIndicatorId,
                offsets,
                BattleField.Instance.BoardToWorldSpace(skillAction.ActionUser.ghost.BoardPosition));

            float rot = BattleField.HexRotations.TryGetValue(currentDirection, out var r) ? r : 0f;
            pc.Indicators.SetAreaRotation(
                AreaIndicatorId,
                skillAction.ActionUser.ghost.transform.position,
                rot);
        }
    }

    private class IgnoreUnits : Buff
    {
        public GameObject Icon { get; }
        public override bool IsBuff => true;
        System.Action<object> buffRemover;
        public IgnoreUnits()
        {
            Name = null;
        }

        public override bool isType(BuffType t)
        {
            return t == BuffType.Ghost;
        }

        public override float getModifierOfType(BuffType t)
        {
            if (t == BuffType.Ghost)
            {
                return -10f;
            }
            return 0f;
        }

        public override void OnApply(Actor c)
        {
            AfflictedCharacter = c;
        }

        public override void OnTrigger()
        {
        }

        public override void OnRemove()
        {
        }
    }
}


