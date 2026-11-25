using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class WildBlazeSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VFXWrapper BlazeVFX;
    [SerializeField] public GameObject SkillToken;
    [SerializeField] public GameObject OnFirePrefab;

    public string SkillName => "Wild Blaze";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new WildBlaze(weapon, this);
    }

    private class WildBlaze : SkillAction, AxialAiming, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => AxialDirectionCodec.Instance;
        private const int BlazeActionCost = 3;
        private const int BlazeStaminaCost = 25;
        private const float AttackMultiplier = 1f;
        private const float FireMaxHealthDamage = 0.05f;
        private const int FireDuration = 3;

        private readonly WildBlazeSkill skillObj;
        private List<IActionBit> bits;
        private List<List<Vector2Int>> hitLayers;
        private Vector2Int targetDirection;
        public Vector2Int SelectedDirection => targetDirection;
        private Vector2Int origin;
        private Vector2Int? originOverride;
        private bool hasTargetDirection;

        public override string ActionName => skillObj.SkillName;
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
        public override ResourceCost BaseCost => new ResourceCost(ac: BlazeActionCost, stm: BlazeStaminaCost);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public float Damage(int ind = 0) => ind == 0 ? Weapon.ATK * AttackMultiplier : 0f;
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
            SourceSkill = skill;
        }
        private Vector2Int counterClockwiseDir;
        public void CreateBits()
        {
            bits = new List<IActionBit>();
            hitLayers = new List<List<Vector2Int>>();
            origin = originOverride ?? ActionUser.ghost.BoardPosition;

            // Distance zero is its own layer so the caster's space is hit and
            // ignited before the cone expands outwards.
            AOEHit blazeHit = CreateBlazeHit();
            bits.Add(blazeHit);

            List<Vector2Int> casterLayer = new List<Vector2Int> { origin };
            hitLayers.Add(casterLayer);
            blazeHit.AddSpace(origin);

            if (!hasTargetDirection)
            {
                return;
            }

            int directionIndex = Array.IndexOf(BattleField.AxialDirections, targetDirection);
            if (directionIndex < 0)
            {
                return;
            }

            counterClockwiseDir =
                BattleField.AxialDirections[(directionIndex + 1) % BattleField.AxialDirections.Length];

            // Every a/b combination lies between the selected axial ray and the
            // next counter-clockwise ray. a + b is its hex distance from origin.
            // Both boundary rays are included. The AOE owns every target space,
            // while this layer list preserves their closest-to-furthest order.
            for (int distance = 1; distance <= TargetRange; distance++)
            {
                List<Vector2Int> distanceLayer = new List<Vector2Int>();
                for (int counterClockwiseSteps = 0;
                     counterClockwiseSteps <= distance;
                     counterClockwiseSteps++)
                {
                    int axialSteps = distance - counterClockwiseSteps;
                    Vector2Int boardPosition = origin
                        + targetDirection * axialSteps
                        + counterClockwiseDir * counterClockwiseSteps;

                    if (BattleField.Instance.WithinBounds(boardPosition))
                    {
                        distanceLayer.Add(boardPosition);
                        blazeHit.AddSpace(boardPosition);
                    }
                }

                if (distanceLayer.Count > 0)
                {
                    hitLayers.Add(distanceLayer);
                }
            }
        }

        private AOEHit CreateBlazeHit()
        {
            return new AOEHit
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = Damage(),
            };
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
                ((Hero)ActionUser).FaceDirection(targetDirection + counterClockwiseDir);
                
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);

                yield return new WaitForSeconds(0.8f);

                skillObj.BlazeVFX.transform.position =
                    ActionUser.ObjectTransform.position + Vector3.up * 0.2f;
                float rotation = BattleField.HexRotations.TryGetValue(targetDirection, out float value)
                    ? value
                    : 0f;
                skillObj.BlazeVFX.transform.rotation = Quaternion.Euler(0f, rotation + 60f, 0f);
                for (int i = 0; i < skillObj.BlazeVFX.transform.childCount; i++)
                {
                    skillObj.BlazeVFX.transform.GetChild(i).localScale = Vector3.one * 0.33f * Weapon.Range;
                }
                skillObj.BlazeVFX.Play();

                AOEHit blazeHit = (AOEHit)Bits[0];
                for (int layerIndex = 0; layerIndex < hitLayers.Count; layerIndex++)
                {
                    List<Vector2Int> distanceLayer = hitLayers[layerIndex];
                    foreach (Vector2Int boardPosition in distanceLayer)
                    {
                        string info;
                        blazeHit.HitOn(boardPosition, out info);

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

                    yield return new WaitForSeconds(0.8f / hitLayers.Count);

                    // Separate distance layers by a frame while all spaces in
                    // this AOE layer continue to resolve in the same frame.
                    if (layerIndex < hitLayers.Count - 1)
                    {
                        yield return null;
                    }
                }

                yield return new WaitForSeconds(0.8f);
            }
        }

        public void SetOrigin(Vector2Int og)
        {
            originOverride = og;
            origin = og;
            bits = null;
        }

        public override SimpleAction Copy()
        {
            WildBlaze copy = new WildBlaze(Weapon, skillObj);
            if (originOverride.HasValue) copy.SetOrigin(originOverride.Value);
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
            skillAction.TargetDirection(new Vector2Int(1, 0));

            AOEHit blazeHit = (AOEHit)skillAction.Bits[0];
            List<Vector2Int> offsets = new List<Vector2Int>();
            foreach (Vector2Int boardPosition in blazeHit.TargetSpaces)
            {
                offsets.Add(boardPosition - skillAction.Origin);
            }

            pc.Indicators.ShowArea(
                AreaIndicatorId,
                offsets,
                BattleField.Instance.BoardToWorldSpace(skillAction.ActionUser.ghost.BoardPosition));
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
            float rot = BattleField.HexRotations.TryGetValue(currDirection, out var r) ? r : 0f;
            pc.Indicators.SetAreaRotation(AreaIndicatorId, playerPos, rot);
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
