using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class WakeofBulletsSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public ParticleSystem ContinuousShots;
    [SerializeField] public GameObject Bullet;
    [SerializeField] public GameObject SkillToken;
    [SerializeField] public DashParticles dashParticles;

    public string SkillName => "Wake of Bullets";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new WakeofBullets(weapon, this);
    }

    private class WakeofBullets : SkillAction, AxialSpaceAiming, Movement, SingleTarget, IDamaging, IActionCandidateSource
    {
        public override IChoiceCodec ChoiceCodec => WakeOfBulletsCodec.Instance;
        private WakeofBulletsSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 25);
        public override bool IsAttack => true;
        public float Damage(int ind = 0) => ind == 0 ? 0.2f * Weapon.ATK : 0f;
        public override int TargetRange => Weapon.Range;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private int dashRange;
        private Vector2Int targetDirection;
        public Vector2Int SelectedDirection => targetDirection;
        private Vector2Int targetSpace;
        public Vector2Int TargetedSpace => targetSpace;
        private Vector2Int? originOverride;
        private Vector2Int Origin => originOverride ?? ActionUser.ghost.BoardPosition;
        public int DashRange => dashRange;
        public Vector2Int Destination => targetSpace;
        private List<Vector2Int> _path;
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
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Describe what the skill does.");
                return desc.ToString();
            }
        }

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

        private void CreateBits()
        {
            _bits = new List<IActionBit>();
            Vector2Int location = Origin;
            while (location != targetSpace)
            {
                Vector2Int starting = location;
                location += targetDirection;
                MoveBit moveBit = new MoveBit(ActionUser, starting, location)
                {
                    IsFinalStep = location == targetSpace
                };
                _bits.Add(moveBit);
            }

            IHitBit hb = new SingleTargetHit()
            {
                ActionUser = ActionUser,
                Damage = Damage(),
                Weapon = Weapon,
                Range = TargetRange,
                Target = this.Target,
            };
            _bits.Add(hb);
        }

        internal WakeofBullets(IWeapon weapon, WakeofBulletsSkill skill)
        {
            ActionUser = weapon.Owner;
            Weapon = weapon;
            Owner = weapon.Owner;
            dashRange = 1 + weapon.Owner.MoveSpeed;
            skillObj = skill;
            SourceSkill = skill;
        }

        public void TargetDirection(Vector2Int dir)
        {
            targetDirection = dir;
            _bits = null;
        }
        private bool hasTargetSpace;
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
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                ActionUser.FaceTransform(Target.ObjectTransform);

                yield return new WaitForSeconds(0.25f);
                //ParticleSystem continuousShots = Instantiate(skillObj.ContinuousShots);
                // var emit = continuousShots.emission;
                // emit.rateOverTime = (Bits.Count - 1f) * 4f;
                ActionUser.FacePosition(Destination);
                //total time is 1s

                float tperBit = 1f / (Bits.Count - 1);

                float elapsed = 0f;
                float duration = 0.45f;

                float nextT = tperBit;
                int currBitInd = 0;
                MoveBit currBit = (MoveBit) Bits[currBitInd];;
                bool resolveNextIter = true;

                Vector3 start = ActionUser.ObjectTransform.position;
                Vector3 end = ActionUser.ObjectTransform.position;

                skillObj.dashParticles.StartPlaying(ActionUser.ObjectTransform);
                
                int traveledSpaces = 0;
                while (elapsed < duration)
                {
                    if (resolveNextIter)
                    {
                        resolveNextIter = false;
                        string info;
                        currBit.Resolve(out info);
                        if (info == "fail")
                        {
                            break;
                        }
                        traveledSpaces++;
                        DuelManager.Instance.DispatchCoroutine(BulletCoroutine(null));
                        start = ActionUser.ObjectTransform.position;
                        end = BattleField.Instance.BoardToWorldSpace(currBit.destination);
                    }
                    float t = elapsed / duration;
                    float smoothT = t * t * (3f - 2f * t);

                    float movementT = (smoothT - nextT + tperBit) / tperBit;

                    ActionUser.ObjectTransform.position = Vector3.Lerp(start, end, movementT);

                    if (smoothT > nextT)
                    {
                        currBitInd++;
                        Debug.Log("currBitInd " + currBitInd);
                        currBit = (MoveBit) Bits[currBitInd];
                        nextT += tperBit;
                        resolveNextIter = true;
                    }

                    // Vector3 spawnPosition =
                    // ActionUser.GetProjectileSpawnPoint(Target.ObjectTransform.position);

                    // Vector3 direction = Target.GetModelCenter() - spawnPosition;

                    // continuousShots.transform.SetPositionAndRotation(
                    //     spawnPosition,
                    //     Quaternion.LookRotation(direction, Vector3.up));

                    elapsed += Time.deltaTime;
                    yield return null;
                }

                //continuousShots.Stop();
                skillObj.dashParticles.StopPlaying();

                SingleTargetHit sth = (SingleTargetHit) Bits[Bits.Count - 1];
                sth.Damage = Damage() * traveledSpaces;
                yield return BulletCoroutine(sth);
                
                float buffFloat = (dashRange - traveledSpaces) * 0.1f;
                if (buffFloat > 0f)
                {
                    WakeofBulletsBuff buff = new WakeofBulletsBuff(buffFloat, this);
                    GameObject buffVFX = Instantiate(VFXManager.Instance.GetVFXByName("Buff"), ActionUser.ObjectTransform);
                    buffVFX.transform.localPosition = Vector3.zero;
                    buffVFX.GetComponent<BuffVFX>().SubscribeToBuff(buff);
                    ActionUser.ReceiveBuff(buff);
                }
                
                yield return new WaitForSeconds(0.6f);

            }
        }


        private IEnumerator BulletCoroutine(SingleTargetHit sth, float delay = 0.3f)
        {
            GameObject bullet = Instantiate(skillObj.Bullet);
            Transform t = Target.ObjectTransform;

            Vector3 start = ActionUser.GetProjectileSpawnPoint(t.position);
            Vector3 end = t.position;
            end.y = start.y;

            Vector3 direction = (end - start).normalized;
            bullet.transform.forward = direction;

            Vector3 prestart = start - direction * 1f;
            bullet.transform.position = prestart;

            float elapsed = 0f;
            float duration = delay;
            while (elapsed < duration)
            {
                float time = elapsed/duration;
                time = 1f - (1f - time) * (1f - time);
                bullet.transform.position = Vector3.Lerp(prestart, start, time);
                elapsed += Time.deltaTime;
                yield return null;
            }

            float BulletSpeed = 30f;           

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
            Destroy(bullet);


            if (sth != null)
            {
                string info;
                sth.Resolve(out info);
            }
                
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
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
                    WakeofBullets destinationCandidate = (WakeofBullets)ActionCandidateGenerator.CopyForContext(this, context);
                    destinationCandidate.TargetDirection(direction);
                    if (!destinationCandidate.CanTargetSpace(destination, context)) continue;

                    foreach (ITargetable target in ActionCandidateGenerator.EnumerateTargets(
                                 actor,
                                 destination,
                                 TargetRange,
                                 ((SingleTarget)this).TargetType))
                    {
                        WakeofBullets candidate = (WakeofBullets)ActionCandidateGenerator.CopyForContext(this, context);
                        candidate.TargetDirection(direction);
                        candidate.TargetSpace(destination);
                        candidate.TargetTargetable(target);
                        if (candidate.isInputComplete)
                        {
                            yield return candidate;
                        }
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
            WakeofBullets copy = new WakeofBullets(Weapon, skillObj);
            if (originOverride.HasValue) copy.SetOrigin(originOverride.Value);
            return copy;
        }

        public override bool isInputComplete => Target != null && hasTargetSpace;

        public override IInputHandler GetInputHandler()
        {
            return new WakeofBulletsInput(this);
        }
    }

    private class WakeofBulletsBuff : Buff
    {
        public override bool IsUnique => true;
        float damageBuff;
        SimpleAction applyingAction;
        public WakeofBulletsBuff(float modifier, SimpleAction applying)
        {
            Name = "Damage Boost";
            Duration = BattleDuration.Rounds(1);
            applyingAction = applying;
            Debug.Log("Modifier: " + modifier);
            damageBuff = modifier;   
        }
        public override bool isType(BuffType t)
        {
            return t == BuffType.DamageBonus;
        }
        public override float getModifierOfType(BuffType t)
        {
            if (t == BuffType.DamageBonus)
            {
                return damageBuff;
            }
            return 0f;
        }

        public override bool IsBuff => true;
        private Actor buffed;
        public override void OnApply(Actor c)
        {
            buffed = c;
            c.OnAfterAction += TryRemove;
        }


        public void TryRemove(SimpleAction a)
        {
            if (a.IsAttack && !ReferenceEquals(a, applyingAction))
            {
                buffed.RemoveBuff(this);
            }
        } 

        public override void OnRemove()
        {
            buffed.OnAfterAction -= TryRemove;
        }

    }

    private class WakeofBulletsInput : IInputHandler, IUndoableInput
    {
        private readonly WakeofBullets skillAction;
        private PlayerController pc;
        private const string DashAreaIndicatorId = "AOE";
        private const string DestinationIndicatorId = "Dot";
        private const string TargetIndicatorId = "SingleTarget";
        private const string RangeIndicatorId = "Default";

        private Vector2Int currentDirection = new Vector2Int(1, 0);
        private Vector2Int currentDestination;
        private ITargetable currentTarget;
        private bool hasDestination;
        private int currentStage;

        public WakeofBulletsInput(WakeofBullets action)
        {
            skillAction = action;
        }

        public bool canUndo => currentStage == 1;

        public void Undo()
        {
            currentStage--;
            currentTarget = null;
            pc.Indicators.Hide(TargetIndicatorId);
            pc.Indicators.Hide(RangeIndicatorId);
            AimDash(pc.mousePosAction.ReadValue<Vector2>());
            SetInputPrompt();
        }

        public void FirstInitialize()
        {
            SetInputPrompt(true);
        }

        public void SetController(PlayerController controller)
        {
            pc = controller;
            currentStage = 0;
            pc.Indicators.ShowTarget(TargetIndicatorId, skillAction.ActionUser.BoardPosition);
            pc.Indicators.Hide(TargetIndicatorId);
            pc.Indicators.Hide(RangeIndicatorId);
            AimDash(pc.mousePosAction.ReadValue<Vector2>());
        }

        public void OnMouseDown(Vector2 pos)
        {
            if (currentStage == 1 && currentTarget != null)
            {
                pc.Indicators.SetTargetPressed(TargetIndicatorId, true);
            }
        }

        public void OnMouseUp(Vector2 pos)
        {
            if (currentStage == 0)
            {
                AimDash(pos);
                if (!hasDestination) return;

                skillAction.TargetDirection(currentDirection);
                skillAction.TargetSpace(currentDestination);
                currentStage = 1;

                pc.Indicators.Hide(DashAreaIndicatorId);
                ShowAttackRange();
                UpdateTarget(pos);
                SetInputPrompt();
                return;
            }

            UpdateTarget(pos);
            pc.Indicators.SetTargetPressed(TargetIndicatorId, false);
            if (currentTarget == null) return;

            SimpleAction actionToAdd = skillAction.Copy();
            ((AxialAiming)actionToAdd).TargetDirection(currentDirection);
            ((SpaceTarget)actionToAdd).TargetSpace(currentDestination);
            ((SingleTarget)actionToAdd).TargetTargetable(currentTarget);

            if (!actionToAdd.isInputComplete) return;

            pc.AddAction(actionToAdd);
            ResetForNextAction();
        }

        public void OnMouseMove(Vector2 pos)
        {
            if (currentStage == 0)
            {
                AimDash(pos);
            }
            else
            {
                UpdateTarget(pos);
            }
        }

        private void AimDash(Vector2 pos)
        {
            Space hoveredSpace = pc.RaycastSpace(pos);
            Vector2Int origin = skillAction.ActionUser.ghost.BoardPosition;
            hasDestination = hoveredSpace != null
                && TryGetDashTarget(hoveredSpace.boardPosition, origin, out currentDirection, out currentDestination);

            if (!hasDestination)
            {
                Vector2Int projectedDirection = pc.RayCastAxialDirection(
                    pos, pc.AssignedCharacter.ghost.transform.position);
                if (projectedDirection != Vector2Int.zero)
                {
                    currentDirection = projectedDirection;
                }

                int projectedDistance = hoveredSpace != null
                    ? Mathf.Clamp(BattleField.Distance(origin, hoveredSpace.boardPosition), 1, skillAction.DashRange)
                    : skillAction.DashRange;

                hasDestination = TryProjectDashTarget(
                    origin, currentDirection, projectedDistance, out currentDestination);
            }

            int length = hasDestination ? BattleField.Distance(origin, currentDestination) : 0;
            DrawDashIndicator(origin, length);

            if (hasDestination)
            {
                pc.Indicators.ShowPoint(DestinationIndicatorId, currentDestination);
            }
            else
            {
                pc.Indicators.Hide(DestinationIndicatorId);
            }
        }

        private bool TryGetDashTarget(
            Vector2Int boardPosition,
            Vector2Int origin,
            out Vector2Int direction,
            out Vector2Int destination)
        {
            Vector2Int delta = boardPosition - origin;
            int distance = BattleField.Distance(origin, boardPosition);
            direction = Vector2Int.zero;
            destination = boardPosition;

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

        private bool TryProjectDashTarget(
            Vector2Int origin,
            Vector2Int direction,
            int distance,
            out Vector2Int destination)
        {
            destination = origin;
            if (direction == Vector2Int.zero) return false;

            for (int i = Mathf.Min(distance, skillAction.DashRange); i > 0; i--)
            {
                Vector2Int projectedSpace = origin + direction * i;
                if (BattleField.Instance.WithinBounds(projectedSpace))
                {
                    destination = projectedSpace;
                    return true;
                }
            }

            return false;
        }

        private void DrawDashIndicator(Vector2Int origin, int length)
        {
            List<Vector2Int> offsets = new List<Vector2Int>();
            for (int i = 1; i <= length; i++)
            {
                offsets.Add(new Vector2Int(i, 0));
            }

            Vector3 originPosition = BattleField.Instance.BoardToWorldSpace(origin);
            pc.Indicators.ShowArea(DashAreaIndicatorId, offsets, originPosition);

            float rotation = BattleField.HexRotations.TryGetValue(currentDirection, out var value)
                ? value
                : 0f;
            pc.Indicators.SetAreaRotation(DashAreaIndicatorId, originPosition, rotation);
        }

        private void ShowAttackRange()
        {
            pc.Indicators.ShowRadius(
                RangeIndicatorId,
                currentDestination,
                skillAction.TargetRange);
        }

        private void UpdateTarget(Vector2 pos)
        {
            ITargetable target = pc.RaycastEnemy(pos);
            currentTarget = target != null
                && BattleField.InRange(skillAction.TargetRange, currentDestination, target.BoardPosition)
                    ? target
                    : null;

            if (currentTarget != null)
            {
                pc.Indicators.ShowTarget(TargetIndicatorId, currentTarget.BoardPosition);
            }
            else
            {
                pc.Indicators.Hide(TargetIndicatorId);
            }
        }

        private void ResetForNextAction()
        {
            currentStage = 0;
            currentTarget = null;
            pc.Indicators.Hide(TargetIndicatorId);
            pc.Indicators.Hide(RangeIndicatorId);
            AimDash(pc.mousePosAction.ReadValue<Vector2>());
            SetInputPrompt();
        }

        private void SetInputPrompt(bool show = false)
        {
            string prompt = currentStage == 0 ? "Dash" : "Attack";
            string message = $"<sprite name=\"LeftClick\"> {prompt}";
            if (show)
                pc.InputPrompts.Show(message);
            else
                pc.InputPrompts.UpdateText(message);
        }

        public void InitializeInput()
        {
            pc?.Indicators.Hide(RangeIndicatorId);
        }

        public void HideIndicators()
        {
            pc?.Indicators.Hide(DashAreaIndicatorId);
            pc?.Indicators.Hide(DestinationIndicatorId);
            pc?.Indicators.Hide(TargetIndicatorId);
            pc?.Indicators.Hide(RangeIndicatorId);
        }

        public void OnAltUp(Vector2 pos) { }
        public void OnAltDown(Vector2 pos) { }
        public void Enter() { }
        public void Exit() { }
    }

    private sealed class WakeOfBulletsCodec : IChoiceCodec
    {
        public static readonly WakeOfBulletsCodec Instance = new WakeOfBulletsCodec();

        // Body: direction byte, destination x/y, target DuelID.
        public void Write(SimpleAction action, BinaryWriter writer)
        {
            if (action is not WakeofBullets || !action.isInputComplete)
                throw new InvalidDataException("Wake of Bullets choice is incomplete");

            AxialSpaceCodec.WriteFields(action, writer);
            SingleTargetCodec.Instance.Write(action, writer);
        }

        public void ReadInto(SimpleAction action, BinaryReader reader)
        {
            if (action is not WakeofBullets wake)
                throw new InvalidDataException("Wake of Bullets choice requires its skill action");

            AxialSpaceCodec.ReadFields(action, reader, true, 13);
            SingleTargetCodec.Instance.ReadInto(action, reader);

            bool legalTarget = false;
            foreach (ITargetable candidate in ActionCandidateGenerator.EnumerateTargets(
                         action.ActionUser, wake.TargetedSpace, action.TargetRange, ((SingleTarget)wake).TargetType))
            {
                if (!ReferenceEquals(candidate, wake.Target)) continue;
                legalTarget = true;
                break;
            }
            if (!legalTarget)
                throw new InvalidDataException("Wake of Bullets target is outside the legal target area");
            if (!action.isInputComplete)
                throw new InvalidDataException("Wake of Bullets action is incomplete after decoding");
        }
    }
}
