using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class LeapStrikeSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject slashBullet;
    [SerializeField] public Transform dashTrail;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;

    public string SkillName => skillData.DisplayName;

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new LeapStrike(weapon, this);
    }

    public class LeapStrike : SkillAction, Movement, AxialSpaceAiming, IDamaging, IActionCandidateSource
    {
        public override IChoiceCodec ChoiceCodec => AxialSpaceCodec.SpaceFirst;
        private LeapStrikeSkill skillObj;

        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 3, stm: 25);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Owner.STR / 5;
        public float Damage(int ind = 0) => ind == 0 ? 0.75f * Weapon.ATK : 0f;
        public override Actor ActionUser { get; }

        //Movement
        public int spacesLeft {get; private set; }
        public Vector2Int Starting {get; private set; }
        public Vector2Int Destination {get; private set; }
        public Vector2Int TargetedSpace => Destination;
        private bool hasDestination;
        private Vector2Int? originOverride;
        private Vector2Int Origin => originOverride ?? ActionUser.ghost.BoardPosition;
        public List<Vector2Int> path
        {
            get
            {
                List<Vector2Int> ret = new List<Vector2Int>
                {
                    Starting,
                    Destination
                };
                return ret;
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

        public LeapStrike(IWeapon weapon, LeapStrikeSkill skill)
        {
            ActionUser = weapon.Owner;
            Weapon = weapon;
            Owner = weapon.Owner;
            spacesLeft = TargetRange;
            skillObj = skill;
            SourceSkill = skill;
        }

        public void CreateBits()
        {
            _bits = new List<IActionBit>();
            _bits.Add(new MoveBit(ActionUser, Starting, Destination));
            AOEHit aoeDamage = new AOEHit()
            {
                ActionUser = ActionUser,
                Damage = Damage(),
                Weapon = Weapon
            };

            AOEHit aoeDamage2 = new AOEHit()
            {
                ActionUser = ActionUser,
                Damage = Damage(),
                Weapon = Weapon
            };

            aoeDamage.AddSpace(Destination + targetDirection);
            aoeDamage2.AddSpace(Destination + targetDirection);
            aoeDamage2.AddSpace(Destination + targetDirection * 2);
            aoeDamage2.AddSpace(Destination + targetDirection * 3);

            _bits.Add(aoeDamage);
            _bits.Add(aoeDamage2);
        }

        

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                
                
                yield return new WaitForSeconds(0.25f);
                ActionUser.FaceDirection(targetDirection);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                float elapsed = 0f;
                float arcHeight = 4f;
                float time = 1f;
                Vector3 start = BattleField.Instance.BoardToWorldSpace(ActionUser.BoardPosition);
                Vector3 end = BattleField.Instance.BoardToWorldSpace(Destination);


                skillObj.dashTrail.transform.position = ActionUser.GetModelCenter();
                skillObj.dashTrail.transform.rotation = ActionUser.CharAnimator.Animator.transform.rotation;
                skillObj.dashTrail.SetParent(ActionUser.CharAnimator.Animator.transform);
                skillObj.dashTrail.gameObject.SetActive(true);
                Bits.ElementAt(0).Resolve(out string moveInfo);
                if (moveInfo == "fail")
                {
                    skillObj.dashTrail.gameObject.SetActive(false);
                    yield break;
                }

                while (elapsed < time)
                {
                    float t = elapsed / time;
                    Vector3 linearPos = Vector3.Lerp(start, end, t);
                    float yOffset = arcHeight * 4f * (t - t * t);
                    ActionUser.ObjectTransform.position = new Vector3(linearPos.x, linearPos.y + yOffset, linearPos.z);

                    elapsed += Time.deltaTime;
                    yield return null;
                }
                ActionUser.ObjectTransform.position = end;
                string info;
                Bits[1].Resolve(out info);

                AOEHit slashHit = (AOEHit) Bits[2];
                GameObject bullet = Instantiate(skillObj.slashBullet);
                bullet.transform.position = end;

                Vector3 slashDirection = BattleField.Instance.BoardToWorldSpace(Destination + targetDirection) - end;
                slashDirection.y = 0f;
                bullet.transform.forward = slashDirection.normalized;

                const float bulletSpeed = 20f;
                foreach (Vector2Int targetSpace in slashHit.TargetSpaces)
                {
                    Vector3 targetPosition = BattleField.Instance.BoardToWorldSpace(targetSpace);
                    while ((bullet.transform.position - targetPosition).sqrMagnitude > 0.0001f)
                    {
                        bullet.transform.position = Vector3.MoveTowards(
                            bullet.transform.position,
                            targetPosition,
                            bulletSpeed * Time.deltaTime);
                        yield return null;
                    }

                    bullet.transform.position = targetPosition;
                    slashHit.HitOn(targetSpace, out info);
                }

                skillObj.dashTrail.gameObject.SetActive(false);
                yield return new WaitForSeconds(0.5f);
            }
        }

        public bool CanTargetSpace(Vector2Int boardSpace, ActionPlanningContext context)
        {
            Actor actor = context.Actor ?? ActionUser;
            return CanTargetSpace(boardSpace, context.GetPosition(actor), context);
        }

        private bool CanTargetSpace(Vector2Int boardSpace, Vector2Int origin, ActionPlanningContext context)
        {
            Space destinationSpace = BattleField.Instance.SpaceAt(boardSpace);
            return destinationSpace != null
                && boardSpace != origin
                && !context.IsOccupied(boardSpace)
                && BattleField.InRange(spacesLeft, origin, boardSpace);
        }

        public void TargetSpace(Vector2Int boardSpace)
        {
            TargetSpace(boardSpace, new ActionPlanningContext(ActionUser));
        }

        private void TargetSpace(Vector2Int boardSpace, ActionPlanningContext context)
        {
            if (!CanTargetSpace(boardSpace, Origin, context))
            {
                Debug.Log("out of range");
                return;
            }

            Starting = Origin;
            Destination = boardSpace;
            hasDestination = true;
            _bits = null;
        }

        public void SetOrigin(Vector2Int og)
        {
            originOverride = og;
            Starting = og;
            _bits = null;
        }
        private Vector2Int targetDirection;
        public Vector2Int SelectedDirection => targetDirection;
        private bool hasTargetDirection;
        public void TargetDirection(Vector2Int dir)
        {
            if (!BattleField.AxialDirections.Contains(dir)) return;

            targetDirection = dir;
            hasTargetDirection = true;
            CreateBits();
        }

        public IEnumerable<SimpleAction> GenerateCandidates(ActionPlanningContext context)
        {
            Actor actor = context.Actor ?? ActionUser;
            if (actor == null || BattleField.Instance == null) yield break;

            Vector2Int origin = context.GetPosition(actor);
            foreach (Vector2Int destination in ActionCandidateGenerator.EnumerateSpaces(
                         origin,
                         TargetRange))
            {
                foreach (Vector2Int direction in BattleField.AxialDirections)
                {
                    LeapStrike candidate = (LeapStrike)ActionCandidateGenerator.CopyForContext(this, context);
                    if (!candidate.CanTargetSpace(destination, context)) continue;

                    candidate.TargetSpace(destination, context);
                    candidate.TargetDirection(direction);
                    if (candidate.isInputComplete)
                    {
                        yield return candidate;
                    }
                }
            }
        }

        public override SimpleAction Copy()
        {
            LeapStrike copy = new LeapStrike(Weapon, skillObj);
            if (originOverride.HasValue) copy.SetOrigin(originOverride.Value);
            return copy;
        }

        public override bool isInputComplete => hasDestination && hasTargetDirection;
        public override IInputHandler GetInputHandler()
        {
            return new LeapStrikeInput(this);
        }
    }

    public class LeapStrikeInput : IInputHandler, IUndoableInput
    {
        private const string PointIndicatorId = "Dot";
        private const string GhostIndicatorId = "ghost1";
        private const string AreaIndicatorId = "AOE";

        protected LeapStrike leapStrike;
        protected PlayerController pc;
        protected int range;
        protected int currentStage;
        public LeapStrikeInput(LeapStrike ls)
        {
            leapStrike = ls;
            range = leapStrike.TargetRange;
        }

        public virtual void FirstInitialize()
        {
            pc.InputPrompts.Show("<sprite name=\"LeftClick\"> Leap");
        }

        public virtual void SetController(PlayerController c)
        {
            pc = c;
            pc.Indicators.ShowPoint(PointIndicatorId, leapStrike.ActionUser.ghost.BoardPosition);
            pc.Indicators.Hide(GhostIndicatorId);

            currentStage = 0;
        }

        private Space hoveredSpace;
        private Vector2Int lockedTargetSpace;
        private Vector2Int currDir;

        public bool canUndo => currentStage == 1;

        public void Undo()
        {
            currentStage--;
            pc.Indicators.Hide(GhostIndicatorId);
            pc.Indicators.Hide(AreaIndicatorId);
            pc.DefaultInitializeInput(leapStrike);
            pc.Indicators.ShowPoint(PointIndicatorId, leapStrike.ActionUser.ghost.BoardPosition);
            pc.InputPrompts.UpdateText("<sprite name=\"LeftClick\"> Leap");
        }

        public virtual void OnMouseDown(Vector2 pos)
        {
            
        }

        public virtual void OnMouseUp(Vector2 pos)
        {   
            if (currentStage == 0)
            {
                Space s = hoveredSpace;
                leapStrike.TargetSpace(s.boardPosition);
                lockedTargetSpace = s.boardPosition;
                currentStage++;

                pc.Indicators.ShowGhost(GhostIndicatorId, s.boardPosition);

                leapStrike.TargetDirection(new Vector2Int(1, 0));
                leapStrike.CreateBits();

                AOEHit aoe = (AOEHit) leapStrike.Bits[2];
                List<Vector2Int> offsets = new List<Vector2Int>();
                foreach (Vector2Int boardLoc in aoe.TargetSpaces)
                {
                    offsets.Add(boardLoc - leapStrike.Destination);
                }
                pc.Indicators.ShowArea(
                    AreaIndicatorId,
                    offsets,
                    BattleField.Instance.BoardToWorldSpace(lockedTargetSpace));
                AimBasedOnInput(pc.mousePosAction.ReadValue<Vector2>());
                
                pc.InputPrompts.UpdateText("<sprite name=\"LeftClick\"> Strike");
                return;
            } 
            else if (currentStage == 1)
            {
                SimpleAction toAdd = leapStrike.Copy();
                ((SpaceTarget) toAdd).TargetSpace(lockedTargetSpace);
                ((AxialAiming) toAdd).TargetDirection(currDir);

                pc.AddAction(toAdd); 
                pc.Indicators.HideAll();

                pc.DefaultInitializeInput(leapStrike);
                pc.Indicators.ShowPoint(PointIndicatorId, leapStrike.ActionUser.ghost.BoardPosition);
                currentStage = 0;     
                pc.InputPrompts.UpdateText("<sprite name=\"LeftClick\"> Leap");
            }     
        }
        public virtual void OnMouseMove(Vector2 pos)
        {
            if (currentStage == 0)
            {
                Space s = pc.RaycastSpace(pos);
                if (s == null) return;
                if (!BattleField.InRange(leapStrike.TargetRange, s.boardPosition, pc.AssignedCharacter.ghost.BoardPosition))
                {
                    s = SpaceClosestToCursorInRange(pos);
                    if (s == null) return;
                }
                hoveredSpace = s;
                pc.Indicators.ShowPoint(PointIndicatorId, s.gameObject.transform.position);
            }
            else if (currentStage == 1)
            {
                AimBasedOnInput(pos);
            }
                
        }

        protected void AimBasedOnInput(Vector2 pos)
        {
            Vector3 playerPos = BattleField.Instance.BoardToWorldSpace(lockedTargetSpace);
            currDir = pc.RayCastAxialDirection(pos, playerPos);
            float rot = BattleField.HexRotations.TryGetValue(currDir, out var r) ? r : 0f;
            pc.Indicators.SetAreaRotation(AreaIndicatorId, playerPos, rot);
        }

        protected Space SpaceClosestToCursorInRange(Vector2 pos)
        {
            Vector2Int origin = pc.AssignedCharacter.ghost.BoardPosition;
            Space closestSpace = null;
            float closestDistance = float.PositiveInfinity;

            foreach (Vector2Int offset in BattleField.Instance.GetAreaOfEffect(leapStrike.TargetRange))
            {
                Space candidate = BattleField.Instance.SpaceAt(origin + offset);
                if (candidate == null) continue;

                Vector3 screenPosition = pc.PlayerCamera.main.WorldToScreenPoint(candidate.gameObject.transform.position);
                if (screenPosition.z < 0f) continue;

                float distance = ((Vector2)screenPosition - pos).sqrMagnitude;
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestSpace = candidate;
                }
            }

            return closestSpace;
        }

        public virtual void OnAltUp(Vector2 pos)
        {
            
        }

        public virtual void OnAltDown(Vector2 pos)
        {
            
        }

        public virtual void InitializeInput()
        {
            pc.DefaultInitializeInput(leapStrike);
        }

        public virtual void HideIndicators()
        {
            if (pc == null) return;
            pc.Indicators.Hide("Default");
            pc.Indicators.Hide(PointIndicatorId);
            pc.Indicators.Hide(GhostIndicatorId);
            pc.Indicators.Hide(AreaIndicatorId);
        }

        public void Enter() {}
        public void Exit() {}
            

    }
}


