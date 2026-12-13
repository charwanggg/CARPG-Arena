using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DashingPierceSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public DashParticles dashParticles;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    public string SkillName => skillData.DisplayName;
    public float stacks { get; private set; }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new DashingPierce(Weapon, this);
    }

    private class DashingPierce : SkillAction, AxialSpaceAiming, Movement, IDamaging, IActionCandidateSource
    {
        public override IChoiceCodec ChoiceCodec => AxialSpaceCodec.DirectionFirst;
        private readonly DashingPierceSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 3, stm: 25);
        public override bool IsAttack => true;
        public override int TargetRange => ActionUser.MoveSpeed * 2;
        public float Damage(int ind = 0) => ind == 0 ? Weapon.ATK + ((Hero)ActionUser).SPD : 0f;
        public override Actor ActionUser { get; }
        private readonly int dashRange;
        private Vector2Int targetDirection;
        public Vector2Int SelectedDirection => targetDirection;
        private Vector2Int targetSpace;
        public Vector2Int TargetedSpace => targetSpace;
        private Vector2Int? originOverride;
        private Vector2Int Origin => originOverride ?? ActionUser.ghost.BoardPosition;
        private List<Vector2Int> plannedPath;
        public int DashRange => dashRange;
        public Vector2Int Destination => plannedPath == null ? Origin : plannedPath[^1];
        public List<Vector2Int> path => plannedPath ?? new List<Vector2Int> { Origin };
        public int spacesLeft => Mathf.Max(0, dashRange - (path.Count - 1));
        private List<IActionBit> _bits;
        public override string Description => SkillData.ParseDescriptionAction(this, skillObj.skillData);
        public override List<IActionBit> Bits => _bits ??= CreateBits();
        public DashingPierce(IWeapon wObj, DashingPierceSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
            SourceSkill = skObj;
            dashRange = ((Hero)ActionUser).MoveSpeed * 2;
        }

        private List<IActionBit> CreateBits()
        {
            var bits = new List<IActionBit>();
            if (!isInputComplete) return bits;

            AOEHit hb = new AOEHit()
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = Damage(),
            };
            bits.Add(hb);

            for (int i = 1; i < plannedPath.Count - 1; i++)
            {
                hb.AddSpace(plannedPath[i]);
            }
            Vector2Int spaceAhead = Destination + targetDirection;
            if (BattleField.Instance.WithinBounds(spaceAhead)) hb.AddSpace(spaceAhead);

            // The AI simulates the landing. Live movement resolves every step for tile effects.
            if (plannedPath.Count > 1) bits.Add(new MoveBit(ActionUser, plannedPath[0], Destination));
            return bits;
        }

        public void TargetDirection(Vector2Int dir)
        {
            targetDirection = dir;
            plannedPath = null;
            _bits = null;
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
            TargetSpace(coords, Origin, new ActionPlanningContext(ActionUser));
        }

        private void TargetSpace(Vector2Int coords, Vector2Int origin, ActionPlanningContext context)
        {
            if (!CanTargetSpace(coords, origin)) return;

            targetSpace = coords;
            Vector2Int landing = FindLandingSpace(origin, targetDirection, coords, context);
            plannedPath = new List<Vector2Int> { origin };
            for (Vector2Int position = origin; position != landing;)
            {
                position += targetDirection;
                plannedPath.Add(position);
            }
            _bits = null;
        }

        public Vector2Int PreviewDestination(Vector2Int origin, Vector2Int direction, Vector2Int limit)
        {
            return FindLandingSpace(origin, direction, limit, new ActionPlanningContext(ActionUser));
        }

        private Vector2Int FindLandingSpace(Vector2Int origin, Vector2Int direction, Vector2Int limit,
            ActionPlanningContext context)
        {
            Vector2Int landing = origin;
            while (FindNextLandingSpace(landing, direction, limit, context) is Vector2Int next)
            {
                landing = next;
            }
            return landing;
        }

        private Vector2Int? FindNextLandingSpace(Vector2Int start, Vector2Int direction, Vector2Int limit,
            ActionPlanningContext? context = null)
        {
            for (Vector2Int position = start; position != limit;)
            {
                position += direction;
                Space space = BattleField.Instance.SpaceAt(position);
                if (space == null) break;

                IBoardEntity occupant = space.onThisSpace;
                if (occupant is Terrain || (occupant != null && occupant is not Actor && occupant.IsObstacleTo(ActionUser))) break;
                bool occupied = context?.IsSimulated == true
                    ? context.Value.IsOccupied(position)
                    : occupant != null && (context == null || !ReferenceEquals(occupant, ActionUser));
                if (!occupied) return position;
            }
            return null;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                yield return new WaitForSeconds(0.8f);
                Vector2Int location = plannedPath[0];
                if (ActionUser.BoardPosition != location || !ActionUser.canMove) yield break;

                Owner.FaceDirection(targetDirection);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                yield return new WaitForSeconds(0.45f);
                if (ActionUser.BoardPosition != location || !ActionUser.canMove) yield break;

                AOEHit hb = (AOEHit)Bits[0];
                IgnoreUnits buff = new IgnoreUnits();
                ActionUser.ReceiveBuff(buff);
                skillObj.dashParticles.StartPlaying(ActionUser.ObjectTransform);
                try
                {
                    while (FindNextLandingSpace(location, targetDirection, targetSpace) is Vector2Int landing)
                    {
                        while (location != landing)
                        {
                            Vector2Int next = location + targetDirection;
                            MoveBit moveBit = new MoveBit(ActionUser, location, next)
                            {
                                IsFinalStep = next == landing
                            };
                            Vector3 start = ActionUser.ObjectTransform.position;
                            Vector3 end = BattleField.Instance.BoardToWorldSpace(next);
                            moveBit.Resolve(out string info);
                            if (info == "fail") yield break;

                            const float duration = 0.04f;
                            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
                            {
                                ActionUser.ObjectTransform.position = Vector3.Lerp(start, end, elapsed / duration);
                                yield return null;
                            }
                            if (location != plannedPath[0]) hb.HitOn(location, out _);
                            ActionUser.ObjectTransform.position = end;
                            location = next;
                        }
                    }

                    Vector2Int spaceAhead = location + targetDirection;
                    if (BattleField.Instance.WithinBounds(spaceAhead))
                    {
                        hb.HitOn(spaceAhead, out _);
                    }
                }
                finally
                {
                    ActionUser.RemoveBuff(buff);
                    skillObj.dashParticles.StopPlaying();
                }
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
                Vector2Int? previousLanding = null;
                for (int distance = 1; distance <= DashRange; distance++)
                {
                    Vector2Int destination = origin + direction * distance;
                    DashingPierce candidate = (DashingPierce)ActionCandidateGenerator.CopyForContext(this, context);
                    candidate.TargetDirection(direction);
                    candidate.TargetSpace(destination, origin, context);
                    if (!candidate.isInputComplete || candidate.Destination == previousLanding) continue;

                    previousLanding = candidate.Destination;
                    yield return candidate;
                }
            }
        }

        public void SetOrigin(Vector2Int og)
        {
            originOverride = og;
            plannedPath = null;
            _bits = null;
        }

        public override SimpleAction Copy()
        {
            DashingPierce ret = new DashingPierce(Weapon, skillObj);
            if (originOverride.HasValue) ret.SetOrigin(originOverride.Value);
            return ret;
        }

        public override bool isInputComplete => plannedPath != null;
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

            if (hasCurrentTarget)
            {
                Vector2Int landing = skillAction.PreviewDestination(origin, currentDirection, currentTargetSpace);
                int length = BattleField.Distance(origin, landing);
                if (BattleField.Instance.WithinBounds(landing + currentDirection)) length++;
                DrawDashIndicator(length);
                pc.Indicators.ShowPoint(DestinationIndicatorId, landing);
            }
            else
            {
                DrawDashIndicator(0);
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

        public override void OnRemove()
        {
        }
    }
}


