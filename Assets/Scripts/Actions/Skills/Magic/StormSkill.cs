using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.VFX;

public class StormSkill : MonoBehaviour, ISkillObj
{
    public const int StormRadius = 3;
    public const int StormDuration = 3;

    [SerializeField] private AnimationClip stormSummonAnim;
    [SerializeField] private AnimationClip thunderboltAnim;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    [SerializeField] private GameObject ThunderBolt;

    private Vector2Int stormCenter;
    private int roundsRemaining;
    private DuelManager subscribedManager;
    private IWeapon inputWeapon;

    public string SkillName => skillData.DisplayName;
    private bool IsActive;
    public System.Action<bool> OnStormActiveChangeDuringDeclaration;

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return IsActive ? new Thunderbolt(weapon, this) : new StormSummon(weapon, this);
    }

    public SimpleAction CreateNetworkAction(IWeapon weapon, byte phase)
    {
        return phase switch
        {
            0 => new StormSummon(weapon, this),
            1 => new Thunderbolt(weapon, this),
            _ => null
        };
    }

    private bool InStormRange(Vector2Int position)
    {
        return IsActive && BattleField.InRange(StormRadius, stormCenter, position);
    }

    public void InstantResolveSetStorm(Vector2Int center)
    {
        stormCenter = center;
        IsActive = true;
        OnStormActiveChangeDuringDeclaration?.Invoke(IsActive);
    }

    private void InstantResolveRemoveStorm()
    {
        IsActive = false;
        OnStormActiveChangeDuringDeclaration?.Invoke(IsActive);
    }


    private void BeginStorm(Vector2Int center, StormSummon action)
    {
        IsActive = true;
        stormCenter = center;
        roundsRemaining = StormDuration;
        if (subscribedManager == null)
        {
            subscribedManager = DuelManager.Instance;
            subscribedManager.OnRoundEnd += TickDuration;
        }
    }

    private void TickDuration()
    {
        if (--roundsRemaining <= 0) EndStorm();
    }

    private void EndStorm()
    {
        IsActive = false;
        roundsRemaining = 0;
        if (subscribedManager != null)
        {
            subscribedManager.OnRoundEnd -= TickDuration;
            subscribedManager = null;
        }
    }

    private void OnDestroy()
    {
        EndStorm();
    }

    private class StormSummon : SkillAction, SpaceTarget, InstantResolution
    {
        public override IChoiceCodec ChoiceCodec => StormSpaceCodec.Summon;
        private readonly StormSkill skillObj;
        private Vector2Int center;
        public Vector2Int TargetedSpace => center;
        private bool hasCenter;

        public override string ActionName => skillObj.SkillName;
        public override string Description => SkillData.ParseDescriptionAction(this, skillObj.skillData);
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 25);
        public override bool IsAttack => false;
        public override int TargetRange => Weapon.Range;
        public override Actor ActionUser { get; }
        public override List<IActionBit> Bits => new List<IActionBit>();
        public override bool isInputComplete => hasCenter;

        internal StormSummon(IWeapon weapon, StormSkill skill)
        {
            Weapon = weapon;
            Owner = weapon.Owner;
            ActionUser = weapon.Owner;
            skillObj = skill;
            SourceSkill = skill;
        }

        public bool CanTargetSpace(Vector2Int position, ActionPlanningContext context)
        {
            Actor actor = context.Actor ?? ActionUser;
            return BattleField.Instance != null
                && BattleField.Instance.WithinBounds(position)
                && BattleField.InRange(TargetRange, context.GetPosition(actor), position);
        }

        public void TargetSpace(Vector2Int position)
        {
            if (!CanTargetSpace(position, new ActionPlanningContext(ActionUser))) return;
            center = position;
            hasCenter = true;
        }

        public void InstantResolve()
        {
            skillObj.InstantResolveSetStorm(center);
        }

        public void Undo()
        {
            skillObj.InstantResolveRemoveStorm();
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.CharAnimator.PlayAnim(skillObj.stormSummonAnim);
                ActionUser.FacePosition(center);
                yield return new WaitForSeconds(0.5f);
                skillObj.BeginStorm(center, this);

                yield return new WaitForSeconds(0.3f);
            }
        }

        public override SimpleAction Copy()
        {
            StormSummon copy = new StormSummon(Weapon, skillObj);
            if (hasCenter) copy.TargetSpace(center);
            return copy;
        }

        public override IInputHandler GetInputHandler()
        {
            skillObj.inputWeapon = Weapon;
            return new StormInput(skillObj);
        }
    }

    private class Thunderbolt : SkillAction, SpaceTarget, IDamaging, IActionCandidateSource
    {
        public override IChoiceCodec ChoiceCodec => StormSpaceCodec.Thunderbolt;
        private readonly StormSkill skillObj;
        private Vector2Int targetSpace;
        public Vector2Int TargetedSpace => targetSpace;
        private bool hasTarget;
        private List<IActionBit> bits;
        public override string ActionName => "Thunderbolt";
        public override string Description =>
            "Select a space inside the storm, regardless of range. Strike an enemy there for 135% AD damage.";
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: Weapon.xA, stm: 10);
        public override bool IsAttack => true;
        public override int TargetRange => StormRadius;
        public override Actor ActionUser { get; }
        public override bool isInputComplete => hasTarget;
        public float Damage(int ind = 0) => ind == 0 ? Weapon.AD * 1.35f : 0f;

        public override List<IActionBit> Bits
        {
            get
            {
                if (bits == null)
                {
                    AOEHit hit = new AOEHit
                    {
                        ActionUser = ActionUser,
                        Weapon = Weapon,
                        Damage = Damage()
                    };
                    if (hasTarget) hit.AddSpace(targetSpace);
                    bits = new List<IActionBit> { hit };
                }
                return bits;
            }
        }

        internal Thunderbolt(IWeapon weapon, StormSkill skill)
        {
            Weapon = weapon;
            Owner = weapon.Owner;
            ActionUser = weapon.Owner;
            skillObj = skill;
            SourceSkill = skill;
        }

        public bool CanTargetSpace(Vector2Int position, ActionPlanningContext context)
        {
            return BattleField.Instance.WithinBounds(position)
                && skillObj.InStormRange(position);
        }

        public void TargetSpace(Vector2Int position)
        {
            if (!CanTargetSpace(position, new ActionPlanningContext(ActionUser))) return;
            targetSpace = position;
            hasTarget = true;
            bits = null;
        }

        public IEnumerable<SimpleAction> GenerateCandidates(ActionPlanningContext context)
        {
            if (!skillObj.IsActive || BattleField.Instance == null) yield break;
            foreach (Vector2Int offset in BattleField.Instance.GetAreaOfEffect(StormRadius))
            {
                Vector2Int position = skillObj.stormCenter + offset;
                if (!CanTargetSpace(position, context)) continue;
                Thunderbolt candidate = new Thunderbolt(Weapon, skillObj);
                candidate.TargetSpace(position);
                yield return candidate;
            }
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.CharAnimator.PlayAnim(skillObj.thunderboltAnim);
                yield return new WaitForSeconds(0.7f);

                ActionUser.FacePosition(targetSpace);
                GameObject g = Instantiate(skillObj.ThunderBolt,
                    BattleField.Instance.BoardToWorldSpace(targetSpace), Quaternion.identity);
                g.GetComponentInChildren<VisualEffect>().Play();

                yield return new WaitForSeconds(0.1f);
                ((AOEHit)Bits[0]).HitOn(targetSpace, out string info);

                yield return new WaitForSeconds(0.4f);
            }
        }

        public override SimpleAction Copy()
        {
            Thunderbolt copy = new Thunderbolt(Weapon, skillObj);
            if (hasTarget) copy.TargetSpace(targetSpace);
            return copy;
        }

        public override IInputHandler GetInputHandler()
        {
            skillObj.inputWeapon = Weapon;
            return new StormInput(skillObj);
        }
    }

    private class StormInput : IInputHandler
    {
        private const string AreaIndicatorId = "AOE";
        private const string stormCenterID = "Dot";
        private readonly StormSkill skillObj;
        private readonly IWeapon weapon;
        private PlayerController pc;
        private Space hoveredSpace;

        internal StormInput(StormSkill skillObj)
        {
            this.skillObj = skillObj;
            weapon = skillObj.inputWeapon;
            skillObj.inputWeapon = null;
            skillObj.OnStormActiveChangeDuringDeclaration += (_) => InitializeInput();
        }

        public void FirstInitialize()
        {
            pc.InputPrompts.Show("<sprite name=\"LeftClick\"> Select");
        }

        public void SetController(PlayerController controller)
        {
            pc = controller;
            OnMouseMove(pc.mousePosAction.ReadValue<Vector2>());

        }

        public void OnMouseDown(Vector2 pos) { }

        public void OnMouseUp(Vector2 pos)
        {
            OnMouseMove(pos);
            if (hoveredSpace == null) return;

            SimpleAction toAdd = skillObj.GetSkillAction(weapon);

            SpaceTarget target = (SpaceTarget)toAdd;
            ActionPlanningContext context = new ActionPlanningContext(toAdd.ActionUser);
            if (!target.CanTargetSpace(hoveredSpace.boardPosition, context)) return;

            target.TargetSpace(hoveredSpace.boardPosition);
            if (toAdd.isInputComplete) pc.AddAction(toAdd);
        }

        public void OnMouseMove(Vector2 position)
        {
            Space space = pc.RaycastSpace(position);
            if (skillObj.IsActive)
            {
                hoveredSpace = space != null && skillObj.InStormRange(space.boardPosition)
                    ? space
                    : SpaceClosestToCursorInRange(position, skillObj.stormCenter, StormRadius);
                pc.Indicators.Hide(stormCenterID);
                if (hoveredSpace != null)
                    pc.Indicators.ShowAreaRadius(AreaIndicatorId, 0,
                        hoveredSpace.gameObject.transform.position);
                else
                    pc.Indicators.Hide(AreaIndicatorId);
            }
            else
            {
                StormSummon stormSummonAction = new StormSummon(weapon, skillObj);
                hoveredSpace = space != null && stormSummonAction.CanTargetSpace(space.boardPosition,
                    new ActionPlanningContext(stormSummonAction.ActionUser))
                    ? space
                    : SpaceClosestToCursorInRange(position,
                        pc.AssignedCharacter.ghost.BoardPosition, stormSummonAction.TargetRange);

                if (hoveredSpace != null)
                {
                    Vector3 targetPosition = hoveredSpace.gameObject.transform.position;
                    pc.Indicators.ShowPoint(stormCenterID, targetPosition);
                    pc.Indicators.ShowAreaRadius(AreaIndicatorId, StormRadius, targetPosition);
                }
                else
                {
                    pc.Indicators.Hide(stormCenterID);
                    pc.Indicators.Hide(AreaIndicatorId);
                }
            }
        }

        private Space SpaceClosestToCursorInRange(Vector2 position, Vector2Int center, int radius)
        {
            Space closestSpace = null;
            float closestDistance = float.PositiveInfinity;

            foreach (Vector2Int offset in BattleField.Instance.GetAreaOfEffect(radius))
            {
                Space candidate = BattleField.Instance.SpaceAt(center + offset);
                if (candidate == null) continue;

                Vector3 screenPosition = pc.PlayerCamera.main.WorldToScreenPoint(candidate.transform.position);
                if (screenPosition.z < 0f) continue;

                float distance = ((Vector2)screenPosition - position).sqrMagnitude;
                if (distance >= closestDistance) continue;

                closestDistance = distance;
                closestSpace = candidate;
            }

            return closestSpace;
        }

        public void OnAltUp(Vector2 pos) { }
        public void OnAltDown(Vector2 pos) { }

        public void InitializeInput()
        {
            if (skillObj.IsActive)
            {
                pc.Indicators.ShowRadius(
                    "Default",
                    skillObj.stormCenter,
                    StormSkill.StormRadius);
                pc.Indicators.Hide(stormCenterID);
            }
            else
            {
                pc.DefaultInitializeInput(skillObj.GetSkillAction(weapon));
            }
        }

        public void HideIndicators()
        {
            pc.Indicators.Hide("Default");
            pc.Indicators.Hide(stormCenterID);
            pc.Indicators.Hide(AreaIndicatorId);
        }

        public void Enter() { }
        public void Exit() { }
    }

    private sealed class StormSpaceCodec : IChoiceCodec
    {
        public static readonly StormSpaceCodec Summon = new StormSpaceCodec(0);
        public static readonly StormSpaceCodec Thunderbolt = new StormSpaceCodec(1);

        private readonly byte phase;

        private StormSpaceCodec(byte phase)
        {
            this.phase = phase;
        }

        // Body: action phase followed by target space x and y.
        public void Write(SimpleAction action, BinaryWriter writer)
        {
            if (!MatchesPhase(action) || !action.isInputComplete)
                throw new InvalidDataException("Storm choice has the wrong action phase or is incomplete");

            writer.Write(phase);
            SpaceTargetCodec.WriteSpace(action, writer);
        }

        public void ReadInto(SimpleAction action, BinaryReader reader)
        {
            if (!MatchesPhase(action) || reader.BaseStream.Length - reader.BaseStream.Position != 9 ||
                reader.ReadByte() != phase)
                throw new InvalidDataException("Invalid Storm action phase or choice length");

            SpaceTargetCodec.ReadSpace(action, reader, 8);
            if (!action.isInputComplete)
                throw new InvalidDataException("Storm action is incomplete after decoding");
        }

        private bool MatchesPhase(SimpleAction action) =>
            phase == 0 ? action is StormSummon : action is Thunderbolt;
    }
}
