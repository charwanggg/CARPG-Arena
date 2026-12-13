using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IronBastionSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    [SerializeField] private AnimationClip animClip;

    public string SkillName => skillData.DisplayName;
    public SimpleAction GetSkillAction(IWeapon weapon) => new IronBastion(weapon, this);

    private sealed class IronBastion : BuffSkillAction<IronBastionBuff>, AxialAiming
    {
        private readonly IronBastionSkill skill;
        public Vector2Int SelectedDirection { get; private set; }
        public override Actor ActionUser => Owner;
        public override string ActionName => skill.SkillName;
        public override string Description => SkillData.ParseDescriptionAction(this, skill.skillData);
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skill.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 10);
        public override bool IsAttack => false;
        public override int TargetRange => 1;
        public override List<IActionBit> Bits { get; } = new List<IActionBit>();
        public override bool isInputComplete => SelectedDirection != Vector2Int.zero;
        public override IChoiceCodec ChoiceCodec => AxialDirectionCodec.Instance;

        public IronBastion(IWeapon weapon, IronBastionSkill skill)
        {
            Weapon = weapon;
            Owner = weapon.Owner;
            SourceSkill = skill;
            this.skill = skill;
        }

        // Only the direction is queued. The guard follows its bearer after casting.
        public void SetOrigin(Vector2Int origin) { }

        public void TargetDirection(Vector2Int direction)
        {
            SelectedDirection = Array.IndexOf(BattleField.AxialDirections, direction) >= 0
                ? direction : Vector2Int.zero;
        }

        public override SimpleAction Copy() =>
            new IronBastion(Weapon, skill);

        public override IInputHandler GetInputHandler() => new IronBastionInput(this);

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                if (!isInputComplete) yield break;
                ActionUser.FaceDirection(SelectedDirection);
                ActionUser.CharAnimator.PlayAnim(skill.animClip);
                ActionUser.ReceiveBuff(new IronBastionBuff(SelectedDirection));
                yield return new WaitForSeconds(0.5f);
            }
        }
    }

    private sealed class IronBastionInput : AxialDirectionInput
    {
        private readonly Vector2Int[] indicatorSpace = new Vector2Int[1];

        public IronBastionInput(AxialAiming aim) : base(aim) { }

        protected override void AimBasedOnInput(Vector2 pos)
        {
            Vector3 center = BattleField.Instance.BoardToWorldSpace(pc.AssignedCharacter.ghost.BoardPosition);
            currDirection = pc.RayCastAxialDirection(pos, center);
            axialAim.TargetDirection(currDirection);
            if (!action.isInputComplete)
            {
                HideIndicators();
                return;
            }

            indicatorSpace[0] = currDirection;
            pc.Indicators.ShowArea(AreaIndicatorId, indicatorSpace, center);
        }

        public override void OnMouseUp(Vector2 pos)
        {
            AimBasedOnInput(pos);
            if (action.isInputComplete) base.OnMouseUp(pos);
        }
    }

    private sealed class IronBastionBuff : DamageNegationBuff
    {
        private readonly Vector2Int direction;
        public override bool IsUnique => true;

        public IronBastionBuff(Vector2Int direction)
        {
            this.direction = direction;
            Name = "Iron Bastion";
            Duration = BattleDuration.Rounds(3);
        }

        public override void OnApply(Actor character) => AfflictedCharacter = character;

        public override float GetNegationBuff(HitInfo hitInfo)
        {
            Actor source = hitInfo.Source;
            if (source == null || AfflictedCharacter == null || source.TeamID == AfflictedCharacter.TeamID)
                return 0f;

            Vector2Int origin = AfflictedCharacter.BoardPosition;
            int distance = BattleField.Distance(origin, source.BoardPosition);
            return distance > 0 && source.BoardPosition - origin == direction * distance ? 0.5f : 0f;
        }
    }
}
