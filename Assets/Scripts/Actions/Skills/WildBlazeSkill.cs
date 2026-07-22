using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class WildBlazeSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationData animData;
    [SerializeField] public VFXWrapper BlazeVFX;
    [SerializeField] public GameObject SkillToken;
    [SerializeField] public GameObject OnFirePrefab;

    public string SkillName => "Wild Blaze";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new WildBlaze(weapon, this);
    }

    private class WildBlaze : WeaponAction, AxialAiming
    {
        private const int BlazeActionCost = 3;
        private const int BlazeStaminaCost = 25;
        private const float AttackMultiplier = 1.2f;
        private const float FireMaxHealthDamage = 0.03f;
        private const int FireDuration = 3;

        private readonly WildBlazeSkill skillObj;
        private List<IActionBit> bits;
        private Vector2Int targetDirection;
        private Vector2Int origin;
        private bool hasTargetDirection;

        public override string Name => skillObj.SkillName;
        public override string Description
        {
            get
            {
                StringBuilder description = new StringBuilder();
                description.AppendLine("Create a wave of fire in an Attack Range Cone, dealing 120% ATK as damage.");
                description.AppendLine("Covered spaces are On Fire for 3 rounds. Enemies entering them take 3% Max HP damage.");
                return description.ToString();
            }
        }
        public override int ActionCost => BlazeActionCost;
        public override int STMCost => BlazeStaminaCost;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public override GameObject Token => skillObj.SkillToken;
        public override Actor ActionUser { get; }
        public override bool isInputComplete => hasTargetDirection;

        public override List<IActionBit> Bits
        {
            get
            {
                if (bits == null)
                {
                    CreateBits();
                }
                return bits;
            }
        }

        public WildBlaze(IWeapon weapon, WildBlazeSkill skill)
        {
            Weapon = weapon;
            Owner = weapon.Owner;
            ActionUser = weapon.Owner;
            skillObj = skill;
        }

        public void CreateBits()
        {
            bits = new List<IActionBit>();
            origin = ActionUser.ghost.BoardPosition;

            AOEHit blazeHit = new AOEHit
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = Weapon.ATK * AttackMultiplier,
            };
            bits.Add(blazeHit);

            if (!hasTargetDirection)
            {
                return;
            }

            int directionIndex = Array.IndexOf(BattleField.AxialDirections, targetDirection);
            if (directionIndex < 0)
            {
                return;
            }

            Vector2Int counterClockwiseDirection =
                BattleField.AxialDirections[(directionIndex + 1) % BattleField.AxialDirections.Length];

            // Every a/b combination lies between the selected axial ray and the
            // next counter-clockwise ray. a + b is its hex distance from origin.
            // Both boundary rays are included.
            for (int distance = 1; distance <= TargetRange; distance++)
            {
                for (int counterClockwiseSteps = 0;
                     counterClockwiseSteps <= distance;
                     counterClockwiseSteps++)
                {
                    int axialSteps = distance - counterClockwiseSteps;
                    Vector2Int boardPosition = origin
                        + targetDirection * axialSteps
                        + counterClockwiseDirection * counterClockwiseSteps;

                    if (BattleField.Instance.WithinBounds(boardPosition))
                    {
                        blazeHit.AddSpace(boardPosition);
                    }
                }
            }
        }

        public void TargetDirection(Vector2Int direction)
        {

            targetDirection = direction;
            hasTargetDirection = true;
            CreateBits();
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.ConsumeSTM(STMCost);
                ((Hero)ActionUser).FaceDirection(targetDirection);
                
                ActionUser.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, Weapon));

                yield return new WaitForSeconds(1f);

                skillObj.BlazeVFX.transform.position =
                        ActionUser.ObjectTransform.position + Vector3.up * 1.4f;
                    float rotation = BattleField.HexRotations.TryGetValue(targetDirection, out float value)
                        ? value
                        : 0f;
                    skillObj.BlazeVFX.transform.rotation = Quaternion.Euler(0f, rotation + 60f, 0f);
                    skillObj.BlazeVFX.Play();

                for (int i = 0; i < skillObj.BlazeVFX.transform.childCount; i++)
                {
                    skillObj.BlazeVFX.transform.GetChild(i).localScale = Vector3.one * 0.33f * Weapon.Range;
                }


                AOEHit blazeHit = (AOEHit)Bits[0];
                string info;
                blazeHit.Resolve(out info);

                foreach (Vector2Int boardPosition in blazeHit.TargetSpaces)
                {
                    Space space = BattleField.Instance.SpaceAt(boardPosition);
                    if (space.fieldCondition != null)
                    {
                        space.RemoveFieldCondition();
                    }

                    space.ApplyFieldCondition(new OnFireField(
                        skillObj.OnFirePrefab,
                        ActionUser.TeamID,
                        FireMaxHealthDamage,
                        FireDuration));
                }

                yield return new WaitForSeconds(1.3f);
            }
        }

        public override SimpleAction Copy()
        {
            WildBlaze copy = new WildBlaze(Weapon, skillObj);
            if (hasTargetDirection)
            {
                copy.TargetDirection(targetDirection);
            }
            return copy;
        }

        public override IInputHandler GetInputHandler()
        {
            return new WildBlazeInput(this);
        }

        internal Vector2Int Origin => origin;
    }

    private class WildBlazeInput : AxialDirectionInput
    {
        private readonly WildBlaze skillAction;

        internal WildBlazeInput(WildBlaze action) : base(action)
        {
            skillAction = action;
        }

        public override void SetController(PlayerController controller)
        {
            pc = controller;
            AOEIndicator = (AOEBuilderIndicator)pc.im.GetIndicatorOfType(
                "AOE", IndicatorType.AOEBuilder);
            skillAction.TargetDirection(new Vector2Int(1, 0));

            AOEIndicator.Reset();
            AOEIndicator.ResetRotation();
            AOEIndicator.Show();

            AOEHit blazeHit = (AOEHit)skillAction.Bits[0];
            foreach (Vector2Int boardPosition in blazeHit.TargetSpaces)
            {
                AOEIndicator.AddSpace(boardPosition - skillAction.Origin);
            }

            AOEIndicator.BuildIndicator();
            AOEIndicator.MoveIndicator(BattleField.Instance.BoardToWorldSpace(
                skillAction.ActionUser.ghost.BoardPosition));
        }

        public override void OnMouseMove(Vector2 position)
        {
            UpdateAim(position);
        }

        public override void OnMouseUp(Vector2 position)
        {
            skillAction.TargetDirection(currDirection);
            SimpleAction actionToAdd = skillAction.Copy();
            ((AxialAiming)actionToAdd).TargetDirection(currDirection);
            pc.AddAction(actionToAdd);
        }

        private void UpdateAim(Vector2 mousePosition)
        {
            Vector3 playerPos = pc.AssignedCharacter.ghost.transform.position;
            currDirection = pc.RayCastAxialOffDirection(mousePosition, playerPos);
            AOEIndicator.ResetRotation();
            float rot = BattleField.HexRotations.TryGetValue(currDirection, out var r) ? r : 0f;
            AOEIndicator.RotateAround(playerPos, rot); 
        }

    }

    internal class OnFireField : IFieldCondition
    {
        private readonly GameObject prefab;
        private readonly int sourceTeamID;
        private readonly float maxHealthDamage;
        private int roundsRemaining;
        private Space space;
        private GameObject fieldConditionObject;
        private bool removed;

        public GameObject FieldConditionObject => fieldConditionObject;

        internal OnFireField(
            GameObject fieldPrefab,
            int ownerTeamID,
            float maxHPDamage,
            int duration)
        {
            prefab = fieldPrefab;
            sourceTeamID = ownerTeamID;
            maxHealthDamage = maxHPDamage;
            roundsRemaining = duration;
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
        }

        private void DurationTickDown()
        {
            roundsRemaining--;
            if (roundsRemaining <= 0 && space != null && space.fieldCondition == this)
            {
                space.RemoveFieldCondition();
            }
        }

        public void HandleApply(Space on)
        {
            space = on;
            if (prefab == null)
            {
                return;
            }

            fieldConditionObject = Instantiate(
                prefab,
                BattleField.Instance.BoardToWorldSpace(on.boardPosition) + Vector3.up * 0.02f,
                Quaternion.identity);
            fieldConditionObject.transform.localScale = new Vector3(
                BattleField.Instance.meter,
                1f,
                BattleField.Instance.meter);
        }

        public void HandleEnter(IBoardEntity unit, Space from)
        {
            if (unit is Actor actor && actor.TeamID != sourceTeamID)
            {
                actor.TakeFinalDamage((int)(maxHealthDamage * actor.MaxHP));
            }
        }

        public void HandleExit(IBoardEntity unit, Space to)
        {
        }

        public void HandleRemove()
        {
            if (removed)
            {
                return;
            }

            removed = true;
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            if (fieldConditionObject != null)
            {
                Destroy(fieldConditionObject);
            }
        }
    }
}
