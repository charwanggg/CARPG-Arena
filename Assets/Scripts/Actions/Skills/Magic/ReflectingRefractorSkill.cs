using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ReflectingRefractorSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] private AnimationClip castAnimClip;
    [SerializeField] private AnimationClip hitAnimClip;
    [SerializeField] private AnimationCurve blendCurve;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    [SerializeField] private RefractorVFX refractorVFX;

    public string SkillName => skillData.DisplayName;

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new ReflectingRefractor(weapon, this);
    }

    private class ReflectingRefractor : SkillAction, SpaceTarget, Originate, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => SpaceTargetCodec.Instance;
        private const int Radius = 1;
        private const int HitCount = 4;
        private const float DamagePerHit = 0.4f;

        private readonly ReflectingRefractorSkill skillObj;
        private List<IActionBit> bits;
        private Vector2Int targetCenter;
        private Vector2Int? originOverride;
        public Vector2Int TargetedSpace => targetCenter;
        private bool hasTarget;

        public override string ActionName => skillObj.SkillName;
        public override string Description => SkillData.ParseDescriptionAction(this, skillObj.skillData);
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 3, stm: 25);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public override Actor ActionUser { get; }
        public override bool isInputComplete => hasTarget;
        public float Damage(int ind = 0) => ind == 0 ? Weapon.ATK * DamagePerHit : 0f;

        public override List<IActionBit> Bits
        {
            get
            {
                if (bits == null) CreateBits();
                return bits;
            }
        }

        internal ReflectingRefractor(IWeapon weapon, ReflectingRefractorSkill skill)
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
                && BattleField.InRange(TargetRange, originOverride ?? context.GetPosition(actor), position);
        }

        public void TargetSpace(Vector2Int position)
        {
            if (!CanTargetSpace(position, new ActionPlanningContext(ActionUser))) return;
            targetCenter = position;
            hasTarget = true;
            bits = null;
        }

        public void SetOrigin(Vector2Int origin) => originOverride = origin;

        private void CreateBits()
        {
            bits = new List<IActionBit>(HitCount);
            for (int i = 0; i < HitCount; i++)
            {
                AOEHit hit = new AOEHit
                {
                    ActionUser = ActionUser,
                    Weapon = Weapon,
                    Damage = Damage()
                };

                if (hasTarget)
                {
                    foreach (Vector2Int offset in BattleField.Instance.GetAreaOfEffect(Radius))
                    {
                        Vector2Int position = targetCenter + offset;
                        if (BattleField.Instance.WithinBounds(position)) hit.AddSpace(position);
                    }
                }

                bits.Add(hit);
            }
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.CharAnimator.PlayAnim(skillObj.castAnimClip);
                ActionUser.FacePosition(targetCenter);
                yield return new WaitForSeconds(0.5f);
                RefractorVFX refractorVFX = Instantiate(skillObj.refractorVFX);
                refractorVFX.transform.position = BattleField.Instance.BoardToWorldSpace(targetCenter);
                refractorVFX.Play();

                yield return new WaitForSeconds(0.2f);
                ActionUser.CharAnimator.PlayAnim(skillObj.hitAnimClip, 0.15f, skillObj.blendCurve);

                yield return new WaitForSeconds(0.5f);

                for (int i = 0; i < HitCount; i++)
                {
                    AOEHit hit = (AOEHit)Bits[i];

                    ActionUser.HandleOnBeforeHit(hit);
                    foreach (Vector2Int position in hit.TargetSpaces)
                    {
                        Space space = BattleField.Instance.SpaceAt(position);
                        ITargetable target = space.onThisSpace as ITargetable;
                        hit.HitOn(position, out string info, false);
                    }
                    yield return new WaitForSeconds(0.2f);
                }

                yield return new WaitForSeconds(0.5f);
            }
        }
        public override SimpleAction Copy()
        {
            ReflectingRefractor copy = new ReflectingRefractor(Weapon, skillObj);
            if (originOverride.HasValue) copy.SetOrigin(originOverride.Value);
            if (hasTarget) copy.TargetSpace(targetCenter);
            return copy;
        }

        public override IInputHandler GetInputHandler()
        {
            return new RefractorInput(this);
        }
    }

    private class RefractorInput : SpaceTargetInput
    {
        private const string AreaIndicatorId = "AOE";

        internal RefractorInput(SpaceTarget target) : base(target) { }

        public override void SetController(PlayerController controller)
        {
            base.SetController(controller);
            pc.Indicators.ShowAreaRadius(AreaIndicatorId, 1,
                pc.AssignedCharacter.ghost.transform.position);
        }

        public override void OnMouseMove(Vector2 position)
        {
            base.OnMouseMove(position);
            if (hoveredSpace != null)
                pc.Indicators.ShowAreaRadius(AreaIndicatorId, 1,
                    hoveredSpace.transform.position);
        }

        public override void HideIndicators()
        {
            base.HideIndicators();
            pc?.Indicators.Hide(AreaIndicatorId);
        }
    }
}
