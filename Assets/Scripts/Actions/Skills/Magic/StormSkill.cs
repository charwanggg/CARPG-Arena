using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StormSkill : MonoBehaviour, ISkillObj
{
    private const int StormRadius = 3;
    private const int StormDuration = 3;

    [SerializeField] private AnimationClip animClip;
    [SerializeField] private GameObject skillToken;

    private Vector2Int stormCenter;
    private int roundsRemaining;
    private bool skipNextRoundEnd;
    private StormSummon summoningAction;
    private DuelManager subscribedManager;

    public string SkillName => "The Storm";
    private bool IsActive => roundsRemaining > 0;

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return IsActive ? new Thunderbolt(weapon, this) : new StormSummon(weapon, this);
    }

    private bool Contains(Vector2Int position)
    {
        return IsActive && BattleField.InRange(StormRadius, stormCenter, position);
    }

    private void BeginStorm(Vector2Int center, StormSummon action)
    {
        stormCenter = center;
        roundsRemaining = StormDuration;
        skipNextRoundEnd = true;
        summoningAction = action;
        if (subscribedManager == null)
        {
            subscribedManager = DuelManager.Instance;
            subscribedManager.OnRoundEnd += TickDuration;
        }
    }

    private void TickDuration()
    {
        if (skipNextRoundEnd)
        {
            skipNextRoundEnd = false;
            return;
        }
        if (--roundsRemaining <= 0) EndStorm();
    }

    private void EndStorm()
    {
        roundsRemaining = 0;
        skipNextRoundEnd = false;
        summoningAction = null;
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

    private class StormSummon : WeaponAction, SpaceTarget, InstantResolution
    {
        private readonly StormSkill skillObj;
        private Vector2Int center;
        private bool hasCenter;

        public override string ActionName => skillObj.SkillName;
        public override string Description =>
            "Create a Radius 3 storm centered on a space in Attack Range. For 3 rounds, cast Thunderbolt inside it.";
        public override GameObject Token => skillObj.skillToken;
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
            if (hasCenter) skillObj.BeginStorm(center, this);
        }

        public void Undo()
        {
            if (skillObj.summoningAction == this) skillObj.EndStorm();
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                if (skillObj.animClip != null) ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                ActionUser.FacePosition(BattleField.Instance.BoardToWorldSpace(center));
                yield break;
            }
        }

        public override SimpleAction Copy()
        {
            StormSummon copy = new StormSummon(Weapon, skillObj);
            if (hasCenter) copy.TargetSpace(center);
            return copy;
        }

        public override IInputHandler GetInputHandler() => new StormSummonInput(this);
    }

    private class Thunderbolt : WeaponAction, SpaceTarget, IDamaging, IActionCandidateSource
    {
        private readonly StormSkill skillObj;
        private Vector2Int targetSpace;
        private bool hasTarget;
        private List<IActionBit> bits;

        public override string ActionName => "Thunderbolt";
        public override string Description =>
            "Select a space inside the storm, regardless of range. Strike an enemy there for 135% AD damage.";
        public override GameObject Token => skillObj.skillToken;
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
        }

        internal Vector2Int StormCenter => skillObj.stormCenter;

        public bool CanTargetSpace(Vector2Int position, ActionPlanningContext context)
        {
            if (BattleField.Instance == null || !BattleField.Instance.WithinBounds(position)
                || !skillObj.Contains(position)) return false;
            return BattleField.Instance.SpaceAt(position).onThisSpace is Actor enemy
                && enemy.HP > 0 && enemy.TeamID != ActionUser.TeamID;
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
                if (!hasTarget || !CanTargetSpace(targetSpace, new ActionPlanningContext(ActionUser)))
                    yield break;
                if (skillObj.animClip != null) ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                ActionUser.FacePosition(BattleField.Instance.BoardToWorldSpace(targetSpace));
                ((AOEHit)Bits[0]).HitOn(targetSpace, out string info);
                if (info == "hit")
                {
                    ITargetable target = BattleField.Instance.SpaceAt(targetSpace).onThisSpace as ITargetable;
                    if (target != null) Weapon.TriggerHitVFX(target.GetModelCenter());
                }
            }
        }

        public override SimpleAction Copy()
        {
            Thunderbolt copy = new Thunderbolt(Weapon, skillObj);
            if (hasTarget) copy.TargetSpace(targetSpace);
            return copy;
        }

        public override IInputHandler GetInputHandler() => new ThunderboltInput(this);
    }

    private class StormSummonInput : SpaceTargetInput
    {
        private const string AreaIndicatorId = "AOE";

        internal StormSummonInput(SpaceTarget action) : base(action) { }

        public override void SetController(PlayerController controller)
        {
            base.SetController(controller);
            if (hoveredSpace != null) ShowArea();
        }

        public override void OnMouseMove(Vector2 position)
        {
            base.OnMouseMove(position);
            if (hoveredSpace != null) ShowArea();
        }

        private void ShowArea()
        {
            pc.Indicators.ShowAreaRadius(AreaIndicatorId, StormRadius,
                hoveredSpace.gameObject.transform.position);
        }

        public override void HideIndicators()
        {
            base.HideIndicators();
            pc?.Indicators.Hide(AreaIndicatorId);
        }
    }

    private class ThunderboltInput : SpaceTargetInput
    {
        private const string AreaIndicatorId = "AOE";
        private readonly Thunderbolt thunderbolt;

        internal ThunderboltInput(Thunderbolt action) : base(action)
        {
            thunderbolt = action;
        }

        public override void SetController(PlayerController controller)
        {
            base.SetController(controller);
            pc.Indicators.ShowAreaRadius(AreaIndicatorId, StormRadius,
                BattleField.Instance.BoardToWorldSpace(thunderbolt.StormCenter));
        }

        public override void OnMouseMove(Vector2 position)
        {
            Space space = pc.RaycastSpace(position);
            hoveredSpace = space != null && spaceTarget.CanTargetSpace(
                space.boardPosition, new ActionPlanningContext(action.ActionUser)) ? space : null;
            if (hoveredSpace != null)
                pc.Indicators.ShowPoint(SpaceIndicatorId, hoveredSpace.gameObject.transform.position);
            else
                pc.Indicators.Hide(SpaceIndicatorId);
        }

        public override void InitializeInput() { }

        public override void HideIndicators()
        {
            base.HideIndicators();
            pc?.Indicators.Hide(AreaIndicatorId);
        }
    }
}
