using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObsidianRainSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] private AnimationClip animClip;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    [SerializeField] public ObsidianActiveRain ActiveRainObject;
    public string SkillName => skillData.DisplayName;

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new ObsidianRain(weapon, this);
    }

    private class ObsidianRain : SkillAction, SpaceTarget, Originate, SpecialCameraRule, EndsTurn,
        IDamaging, IActionCandidateSource
    {
        public override IChoiceCodec ChoiceCodec => SpaceTargetCodec.Instance;
        private const int RainRadius = 1;
        private const int RainDuration = 3;

        private readonly ObsidianRainSkill skillObj;
        private readonly List<IActionBit> bits = new List<IActionBit>();
        private Vector2Int targetedSpace;
        private Vector2Int? originOverride;
        public Vector2Int TargetedSpace => targetedSpace;
        private bool hasTarget;

        public List<Vector3> CriticalLocations
        {
            get
            {
                List<Vector3> ret = new List<Vector3>();
                ret.Add(ActionUser.ObjectTransform.position);
                ret.Add(BattleField.Instance.BoardToWorldSpace(targetedSpace));
                return ret;
            }
        }

        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 2, stm: 25);
        public override bool IsAttack => false;
        public override int TargetRange => Weapon.Range;
        public override Actor ActionUser { get; }
        public override List<IActionBit> Bits => bits;
        public override bool isInputComplete => hasTarget;
        public float Damage(int ind = 0) => ind == 0 ? Weapon.ATK * 0.8f : 0f;

        public override string Description => SkillData.ParseDescriptionAction(this, skillObj.skillData);

        internal ObsidianRain(IWeapon weapon, ObsidianRainSkill skillObj)
        {
            Weapon = weapon;
            Owner = weapon.Owner;
            ActionUser = weapon.Owner;
            this.skillObj = skillObj;
            SourceSkill = skillObj;
        }

        public bool CanTargetSpace(Vector2Int coords, ActionPlanningContext context)
        {
            Actor actor = context.Actor ?? ActionUser;
            return BattleField.Instance.WithinBounds(coords)
                && BattleField.InRange(TargetRange, originOverride ?? context.GetPosition(actor), coords);
        }

        public void TargetSpace(Vector2Int coords)
        {
            if (!CanTargetSpace(coords, new ActionPlanningContext(ActionUser))) return;

            targetedSpace = coords;
            hasTarget = true;
        }

        public void SetOrigin(Vector2Int origin) => originOverride = origin;

        public IEnumerable<SimpleAction> GenerateCandidates(ActionPlanningContext context)
        {
            Vector2Int origin = context.GetPosition(context.Actor ?? ActionUser);
            foreach (Vector2Int center in ActionCandidateGenerator.EnumerateSpaces(origin, TargetRange))
            {
                if (!HasEnemyInRainArea(center, context)) continue;

                ObsidianRain candidate = (ObsidianRain)ActionCandidateGenerator.CopyForContext(this, context);
                candidate.TargetSpace(center);
                if (candidate.isInputComplete) yield return candidate;
            }
        }

        private bool HasEnemyInRainArea(Vector2Int center, ActionPlanningContext context)
        {
            foreach (Vector2Int offset in BattleField.Instance.GetAreaOfEffect(RainRadius))
            {
                if (ActionCandidateGenerator.HasLivingTargetAt(
                    center + offset, ActionUser.TeamID, context, includeSummons: false))
                {
                    return true;
                }
            }

            return false;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                ActionUser.FacePosition(targetedSpace);

                yield return new WaitForSeconds(0.4f);

                ObsidianActiveRain active = Instantiate(skillObj.ActiveRainObject);
                

                active.Initialize(
                    ActionUser,
                    Damage(),
                    targetedSpace,
                    RainRadius,
                    RainDuration
                );

                yield return new WaitForSeconds(1f);
            }
        }

        public override SimpleAction Copy()
        {
            ObsidianRain copy = new ObsidianRain(Weapon, skillObj);
            return copy;
        }

        public override IInputHandler GetInputHandler()
        {
            return new ObsidianRainInput(this);
        }
    }

    public class ObsidianRainInput : SpaceTargetInput
    {
        private const string RainAreaIndicatorId = "AOE";

        public ObsidianRainInput(SpaceTarget rain) : base(rain)
        {
        }

        public override void SetController(PlayerController controller)
        {
            base.SetController(controller);
            pc.Indicators.ShowAreaRadius(
                RainAreaIndicatorId,
                1,
                pc.AssignedCharacter.ghost.transform.position);
        }

        public override void OnMouseMove(Vector2 position)
        {
            base.OnMouseMove(position);
            if (hoveredSpace != null)
            {
                pc.Indicators.ShowAreaRadius(
                    RainAreaIndicatorId,
                    1,
                    hoveredSpace.gameObject.transform.position);
            }
        }

        public override void HideIndicators()
        {
            base.HideIndicators();
            pc?.Indicators.Hide(RainAreaIndicatorId);
        }
    }
}
