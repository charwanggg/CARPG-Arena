using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class ObsidianRainSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] private AnimationClip animClip;
    [SerializeField] private GameObject skillToken;
    [SerializeField] public ObsidianActiveRain ActiveRainObject;
    public string SkillName => "Obsidian Rain";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new ObsidianRain(weapon, this);
    }

    private class ObsidianRain : WeaponAction, SpaceTarget, SpecialCameraRule, EndsTurn
    {
        private const int RainRadius = 1;
        private const int RainDuration = 3;

        private readonly ObsidianRainSkill skillObj;
        private readonly List<IActionBit> bits = new List<IActionBit>();
        private Vector2Int targetedSpace;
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

        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.skillToken;
        public override int ActionCost => 2;
        public override int STMCost => 25;
        public override bool IsAttack => false;
        public override int TargetRange => Weapon.Range;
        public override Actor ActionUser { get; }
        public override List<IActionBit> Bits => bits;
        public override bool isInputComplete => hasTarget;
        private float damage => Weapon.ATK * 0.8f;

        public override string Description
        {
            get
            {
                StringBuilder description = new StringBuilder();
                description.AppendLine("Target a Radius 1 area and create a rain of arrows lasting 3 rounds.");
                description.AppendLine("Enemies that start their turn in the rain take 80% ATK as damage.");
                return description.ToString();
            }
        }

        internal ObsidianRain(IWeapon weapon, ObsidianRainSkill skillObj)
        {
            Weapon = weapon;
            Owner = weapon.Owner;
            ActionUser = weapon.Owner;
            this.skillObj = skillObj;
        }

        public void TargetSpace(Vector2Int coords)
        {
            if (!BattleField.InRange(TargetRange, ActionUser.ghost.BoardPosition, coords)
                || !BattleField.Instance.WithinBounds(coords))
            {
                return;
            }

            targetedSpace = coords;
            hasTarget = true;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.ConsumeSTM(STMCost);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                ActionUser.FacePosition(BattleField.Instance.BoardToWorldSpace(targetedSpace));

                yield return new WaitForSeconds(0.4f);

                ObsidianActiveRain active = Instantiate(skillObj.ActiveRainObject);
                

                active.Initialize(
                    ActionUser,
                    damage,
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
        private AOEBuilderIndicator aoeIndicator;

        public ObsidianRainInput(SpaceTarget rain) : base(rain)
        {
        }

        public override void SetController(PlayerController controller)
        {
            aoeIndicator = (AOEBuilderIndicator)controller.im.GetIndicatorOfType(
                "AOE",
                IndicatorType.AOEBuilder
            );
            aoeIndicator.Reset();
            aoeIndicator.Show();
            aoeIndicator.IndicateRadius(Vector2Int.zero, 1);

            base.SetController(controller);
        }

        public override void OnMouseMove(Vector2 position)
        {
            base.OnMouseMove(position);
            if (hoveredSpace != null)
            {
                aoeIndicator.MoveIndicator(hoveredSpace.gameObject.transform.position);
            }
        }

        public override void HideIndicators()
        {
            base.HideIndicators();
            aoeIndicator?.Hide();
        }
    }
}
