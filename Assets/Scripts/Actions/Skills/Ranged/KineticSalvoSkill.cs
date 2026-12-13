using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class KineticSalvoSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject ArrowPrefab;
    [SerializeField] public GameObject ExplosionVFX;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;

    public string SkillName => skillData.DisplayName;

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new KineticSalvo(weapon, this);
    }

    private class KineticSalvo : SkillAction, AxialSpaceAiming, IDamaging, IActionCandidateSource
    {
        public override IChoiceCodec ChoiceCodec => AxialSpaceCodec.SpaceFirst;
        private readonly KineticSalvoSkill skillObj;

        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: Weapon.xA, stm: 10, ammo: 1);
        public override bool IsAttack => true;
        public float Damage(int ind = 0) => ind == 0 ? 1.25f * Weapon.AD : 0f;

        public override int TargetRange => Weapon.Range;
        public override Actor ActionUser { get; }

        public Vector2Int StartSpace { get; private set; }
        public Vector2Int TargetedSpace => StartSpace;
        public Vector2Int Direction { get; private set; }
        public Vector2Int SelectedDirection => Direction;

        private bool hasStartSpace;
        private Vector2Int? originOverride;
        private Vector2Int Origin => originOverride ?? ActionUser.ghost.BoardPosition;
        private bool hasDirection;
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

        internal KineticSalvo(IWeapon weapon, KineticSalvoSkill skill)
        {
            ActionUser = weapon.Owner;
            Weapon = weapon;
            Owner = weapon.Owner;
            skillObj = skill;
            SourceSkill = skill;
        }

        private void CreateBits()
        {
            _bits = new List<IActionBit>();
            AOEHit hit = new AOEHit
            {
                ActionUser = ActionUser,
                Damage = Damage(),
                Weapon = Weapon,
            };

            foreach (Vector2Int targetSpace in GetTargetSpaces())
            {
                hit.AddSpace(targetSpace);
            }

            _bits.Add(hit);
        }

        private IEnumerable<Vector2Int> GetTargetSpaces()
        {
            if (!hasStartSpace || !hasDirection) yield break;

            for (int i = 0; i < 5; i++)
            {
                Vector2Int targetSpace = StartSpace + Direction * i;
                if (!BattleField.Instance.WithinBounds(targetSpace) ||
                    !BattleField.InRange(TargetRange, Origin, targetSpace))
                {
                    yield break;
                }

                yield return targetSpace;
            }
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {

                AOEHit salvoHit = (AOEHit)Bits[0];
                if (salvoHit.TargetSpaces.Count == 0) yield break;

                Vector3 firstPosition = BattleField.Instance.BoardToWorldSpace(StartSpace);
                Vector3 lastPosition = BattleField.Instance.BoardToWorldSpace(
                    salvoHit.TargetSpaces[salvoHit.TargetSpaces.Count - 1]);
                ActionUser.FacePosition((firstPosition + lastPosition) / 2f);

                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                yield return new WaitForSeconds(0.25f);

                for (int i = 0; i < 5; i++)
                {
                    yield return new WaitForSeconds(0.05f);
                    Vector2Int hitOn = StartSpace + Direction * i;
                    if (BattleField.InRange(TargetRange, ActionUser.BoardPosition, hitOn))
                    {
                        DuelManager.Instance.DispatchCoroutine(ArrowCoroutine(hitOn));
                    }
                    else
                    {
                        break;
                    }
                    //yield return new WaitForSeconds(0.2f);
                }
                yield return new WaitForSeconds(0.7f);
            }
        }

        private IEnumerator ArrowCoroutine(Vector2Int hitOn)
        {
            
            GameObject arrowObj = Instantiate(skillObj.ArrowPrefab);
            Transform arrow = arrowObj.transform;
            Vector3 start = BattleField.Instance.BoardToWorldSpace(ActionUser.BoardPosition) + Vector3.up;
            Vector3 end = BattleField.Instance.BoardToWorldSpace(hitOn) + Vector3.up;
            const float arcHeight = 5f;
            const float totalTime = 0.5f;
            arrow.position = start;

            float gravity = -8f * arcHeight / (totalTime * totalTime);
            float initialVelocityY = (end.y - start.y) / totalTime
                - 0.5f * gravity * totalTime;
            Vector3 horizontalDisplacement = new Vector3(end.x - start.x, 0f, end.z - start.z);
            Vector3 horizontalVelocity = horizontalDisplacement / totalTime;
            Vector3 velocity = new Vector3(
                horizontalVelocity.x,
                initialVelocityY,
                horizontalVelocity.z);
            float elapsed = 0f;

            while (elapsed < totalTime)
            {
                float deltaTime = Time.deltaTime;
                elapsed += deltaTime;
                velocity.y += gravity * deltaTime;
                arrow.position += velocity * deltaTime;

                if (velocity.sqrMagnitude > 0.0001f)
                {
                    arrow.rotation = Quaternion.LookRotation(velocity.normalized);
                }

                yield return null;
            }

            arrow.position = end;
            string info;
            ((AOEHit)Bits[0]).HitOn(hitOn, out info);
            GameObject g = Instantiate(skillObj.ExplosionVFX, end - Vector3.up * 0.5f, Quaternion.identity);

            Destroy(arrowObj);
}

        public bool CanTargetSpace(Vector2Int boardPosition, ActionPlanningContext context)
        {
            Actor actor = context.Actor ?? ActionUser;
            return CanTargetSpace(boardPosition, context.GetPosition(actor));
        }

        private bool CanTargetSpace(Vector2Int boardPosition, Vector2Int origin)
        {
            return BattleField.Instance.WithinBounds(boardPosition)
                && BattleField.InRange(TargetRange, origin, boardPosition);
        }

        public void TargetSpace(Vector2Int boardPosition)
        {
            if (!CanTargetSpace(boardPosition, Origin)) return;

            StartSpace = boardPosition;
            hasStartSpace = true;
            _bits = null;
        }

        public void TargetDirection(Vector2Int direction)
        {
            if (!BattleField.AxialDirections.Contains(direction)) return;

            Direction = direction;
            hasDirection = true;
            CreateBits();
        }

        public IEnumerable<SimpleAction> GenerateCandidates(ActionPlanningContext context)
        {
            Actor actor = context.Actor ?? ActionUser;
            if (actor == null || BattleField.Instance == null) yield break;

            Vector2Int origin = context.GetPosition(actor);
            foreach (Vector2Int startSpace in ActionCandidateGenerator.EnumerateSpaces(
                         origin,
                         TargetRange))
            {
                if (!ActionCandidateGenerator.HasLivingTargetAt(startSpace, actor.TeamID, context)) continue;

                foreach (Vector2Int direction in BattleField.AxialDirections)
                {
                    KineticSalvo candidate = (KineticSalvo)ActionCandidateGenerator.CopyForContext(this, context);
                    if (!candidate.CanTargetSpace(startSpace, context)) continue;

                    candidate.TargetSpace(startSpace);
                    candidate.TargetDirection(direction);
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
            _bits = null;
        }

        public override SimpleAction Copy()
        {
            KineticSalvo copy = new KineticSalvo(Weapon, skillObj);
            if (originOverride.HasValue) copy.SetOrigin(originOverride.Value);
            return copy;
        }

        public override bool isInputComplete => hasStartSpace && hasDirection;

        public override IInputHandler GetInputHandler()
        {
            return new KineticSalvoInput(this);
        }
    }

    private class KineticSalvoInput : IInputHandler
    {
        private readonly KineticSalvo kineticSalvo;
        private PlayerController pc;
        private const string StartPointIndicatorId = "Dot";
        private const string SalvoAreaIndicatorId = "AOE";
        private Space hoveredSpace;
        private Vector2Int lockedStartSpace;
        private Vector2Int currentDirection = new Vector2Int(1, 0);
        private int currentStage;

        public KineticSalvoInput(KineticSalvo kineticSalvo)
        {
            this.kineticSalvo = kineticSalvo;
        }

        public void FirstInitialize()
        {
            SetInputPrompt(true);
        }

        public void SetController(PlayerController controller)
        {
            pc = controller;
            currentStage = 0;
            pc.Indicators.ShowPoint(
                StartPointIndicatorId,
                pc.AssignedCharacter.ghost.BoardPosition);
            pc.Indicators.Hide(SalvoAreaIndicatorId);
            OnMouseMove(pc.mousePosAction.ReadValue<Vector2>());
        }

        public void OnMouseDown(Vector2 pos) { }

        public void OnMouseUp(Vector2 pos)
        {
            if (currentStage == 0)
            {
                if (hoveredSpace == null) return;

                lockedStartSpace = hoveredSpace.boardPosition;
                kineticSalvo.TargetSpace(lockedStartSpace);
                currentStage = 1;

                pc.Indicators.ShowPoint(StartPointIndicatorId, lockedStartSpace);
                AimBasedOnInput(pos);
                SetInputPrompt();
                return;
            }

            AimBasedOnInput(pos);
            SimpleAction actionToAdd = kineticSalvo.Copy();
            ((SpaceTarget)actionToAdd).TargetSpace(lockedStartSpace);
            ((AxialAiming)actionToAdd).TargetDirection(currentDirection);

            if (!actionToAdd.isInputComplete) return;

            pc.AddAction(actionToAdd);
            pc.Indicators.HideAll();
            pc.DefaultInitializeInput(kineticSalvo);
            currentStage = 0;
            pc.Indicators.ShowPoint(
                StartPointIndicatorId,
                pc.AssignedCharacter.ghost.BoardPosition);
            SetInputPrompt();
        }

        public void OnMouseMove(Vector2 pos)
        {
            if (currentStage == 0)
            {
                Space space = pc.RaycastSpace(pos);
                if (space == null) return;

                if (!BattleField.InRange(kineticSalvo.TargetRange, space.boardPosition,
                        pc.AssignedCharacter.ghost.BoardPosition))
                {
                    space = SpaceClosestToCursorInRange(pos);
                    if (space == null) return;
                }

                hoveredSpace = space;
                pc.Indicators.ShowPoint(StartPointIndicatorId, space.boardPosition);
                return;
            }

            AimBasedOnInput(pos);
        }

        private void AimBasedOnInput(Vector2 pos)
        {
            Vector3 center = BattleField.Instance.BoardToWorldSpace(lockedStartSpace);
            Vector2Int direction = pc.RayCastAxialDirection(pos, center);
            if (direction != Vector2Int.zero)
            {
                currentDirection = direction;
            }

            List<Vector2Int> offsets = new List<Vector2Int>();
            for (int i = 0; i < 5; i++)
            {
                Vector2Int targetSpace = lockedStartSpace + currentDirection * i;
                if (!BattleField.Instance.WithinBounds(targetSpace) ||
                    !BattleField.InRange(kineticSalvo.TargetRange,
                        pc.AssignedCharacter.ghost.BoardPosition, targetSpace))
                {
                    break;
                }

                offsets.Add(targetSpace - lockedStartSpace);
            }

            pc.Indicators.ShowArea(SalvoAreaIndicatorId, offsets, center);
        }

        private Space SpaceClosestToCursorInRange(Vector2 pos)
        {
            Vector2Int origin = pc.AssignedCharacter.ghost.BoardPosition;
            Space closestSpace = null;
            float closestDistance = float.PositiveInfinity;

            foreach (Vector2Int offset in BattleField.Instance.GetAreaOfEffect(kineticSalvo.TargetRange))
            {
                Space candidate = BattleField.Instance.SpaceAt(origin + offset);
                if (candidate == null) continue;

                Vector3 screenPosition = pc.PlayerCamera.main.WorldToScreenPoint(candidate.transform.position);
                if (screenPosition.z < 0f) continue;

                float distance = ((Vector2)screenPosition - pos).sqrMagnitude;
                if (distance >= closestDistance) continue;

                closestDistance = distance;
                closestSpace = candidate;
            }

            return closestSpace;
        }

        private void SetInputPrompt(bool show = false)
        {
            string prompt = currentStage == 0 ? "Select Start" : "Fire";
            string message = $"<sprite name=\"LeftClick\"> {prompt}";
            if (show)
                pc.InputPrompts.Show(message);
            else
                pc.InputPrompts.UpdateText(message);
        }

        public void OnAltUp(Vector2 pos) { }
        public void OnAltDown(Vector2 pos) { }

        public void InitializeInput()
        {
            pc.DefaultInitializeInput(kineticSalvo);
        }

        public void HideIndicators()
        {
            pc?.Indicators.Hide("Default");
            pc?.Indicators.Hide(StartPointIndicatorId);
            pc?.Indicators.Hide(SalvoAreaIndicatorId);
        }

        public void Enter() { }
        public void Exit() { }
    }
}
