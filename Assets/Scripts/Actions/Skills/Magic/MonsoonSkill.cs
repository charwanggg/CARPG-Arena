using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class MonsoonSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] private AnimationClip animClip;
    [SerializeField] private GameObject skillToken;

    public string SkillName => "Monsoon";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new Monsoon(weapon, this);
    }

    private class Monsoon : WeaponAction, AxialAiming, IDamaging, SpecialCameraRule
    {
        private const int MonsoonActionCost = 4;
        private const int MonsoonStaminaCost = 20;
        private const float AttackMultiplier = 1.8f;
        private const float SlowPercent = -0.5f;
        private const int SlowDuration = 2;

        private readonly MonsoonSkill skillObj;
        private List<IActionBit> bits;
        private List<List<Vector2Int>> hitLayers;
        private Vector2Int targetDirection;
        private Vector2Int origin;
        private Vector2Int? originOverride;

        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.skillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: MonsoonActionCost, stm: MonsoonStaminaCost);
        public override bool IsAttack => true;
        public override int TargetRange => 20;
        public override Actor ActionUser { get; }
        public override bool isInputComplete => targetDirection != Vector2Int.zero;

        public float Damage(int ind = 0) => ind == 0 ? Weapon.ATK * AttackMultiplier : 0f;

        public override string Description
        {
            get
            {
                StringBuilder description = new StringBuilder();
                description.AppendLine("Create a 3-space-wide rolling wave in a straight direction, dealing 180% ATK.");
                description.AppendLine("Targets hit are slowed by 50% for 2 rounds.");
                return description.ToString();
            }
        }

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
        public List<Vector3> CriticalLocations
        {
            get
            {
                List<Vector3> locations = new List<Vector3>
                {
                    ActionUser.ObjectTransform.position
                };

                List<ITargetable> threatenedTargets = ((AOEHit)Bits[0]).GetAllThreatenedTargets();
                foreach (ITargetable target in threatenedTargets)
                {
                    locations.Add(BattleField.Instance.BoardToWorldSpace(target.BoardPosition));
                }

                if (threatenedTargets.Count == 0)
                {
                    Vector2Int fallbackSpace = ActionUser.BoardPosition + targetDirection * 3;
                    locations.Add(BattleField.Instance.BoardToWorldSpace(fallbackSpace));
                }

                return locations;
            }
        }

        internal Vector2Int Origin => origin;

        internal Monsoon(IWeapon weapon, MonsoonSkill skill)
        {
            Weapon = weapon;
            Owner = weapon.Owner;
            ActionUser = weapon.Owner;
            skillObj = skill;
        }

        private void CreateBits()
        {
            bits = new List<IActionBit>();
            hitLayers = new List<List<Vector2Int>>();
            origin = originOverride ?? ActionUser.ghost.BoardPosition;

            AOEHit hit = new AOEHit
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = Damage(),
            };
            bits.Add(hit);

            int directionIndex = Array.IndexOf(BattleField.AxialDirections, targetDirection);
            if (directionIndex < 0)
            {
                return;
            }

            // For each space on the ray, the two non-ray adjacent spaces nearest
            // the caster are the rear-left and rear-right neighbours.
            Vector2Int rearLeft = BattleField.AxialDirections[(directionIndex + 2) % 6];
            Vector2Int rearRight = BattleField.AxialDirections[(directionIndex + 4) % 6];

            Vector2Int center = origin + targetDirection;
            while (BattleField.Instance.WithinBounds(center))
            {
                List<Vector2Int> layer = new List<Vector2Int>();
                AddLayerSpace(hit, layer, center);
                AddLayerSpace(hit, layer, center + rearLeft);
                AddLayerSpace(hit, layer, center + rearRight);
                hitLayers.Add(layer);

                center += targetDirection;
            }
        }

        private static void AddLayerSpace(
            AOEHit hit,
            List<Vector2Int> layer,
            Vector2Int boardPosition)
        {
            if (!BattleField.Instance.WithinBounds(boardPosition)
                || layer.Contains(boardPosition))
            {
                return;
            }

            hit.AddSpace(boardPosition);
            layer.Add(boardPosition);
        }

        public void TargetDirection(Vector2Int direction)
        {
            targetDirection = direction;
            CreateBits();
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.FaceDirection(targetDirection);
                if (skillObj.animClip != null)
                {
                    ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                }

                yield return new WaitForSeconds(0.5f);

                AOEHit hit = (AOEHit)Bits[0];

                foreach (List<Vector2Int> layer in hitLayers)
                {
                    foreach (Vector2Int boardPosition in layer)
                    {
                        ITargetable target = BattleField.Instance.SpaceAt(boardPosition).onThisSpace
                            as ITargetable;

                        hit.HitOn(boardPosition, out string info, false);
                        if (info == "hit" && target != null)
                        {
                            Weapon.TriggerHitVFX(target.GetModelCenter());
                            if (target is Actor actor)
                            {
                                actor.ReceiveBuff(new MonsoonSlow(SlowPercent, SlowDuration));
                            }
                        }
                    }

                    yield return new WaitForSeconds(0.05f);
                }

                yield return new WaitForSeconds(0.25f);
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
            Monsoon copy = new Monsoon(Weapon, skillObj);
            if (originOverride.HasValue) copy.SetOrigin(originOverride.Value);
            if (targetDirection != Vector2Int.zero)
            {
                copy.TargetDirection(targetDirection);
            }

            return copy;
        }

        public override IInputHandler GetInputHandler()
        {
            return new MonsoonInput(this);
        }
    }

    private class MonsoonInput : AxialDirectionInput
    {
        private readonly Monsoon skillAction;

        internal MonsoonInput(Monsoon action) : base(action)
        {
            skillAction = action;
        }

        public override void SetController(PlayerController controller)
        {
            pc = controller;
            UpdateAim(pc.mousePosAction.ReadValue<Vector2>());
        }

        protected override void AimBasedOnInput(Vector2 position)
        {
            UpdateAim(position);
        }

        private void UpdateAim(Vector2 position)
        {
            Vector3 playerPosition = pc.AssignedCharacter.ghost.transform.position;
            currDirection = pc.RayCastAxialDirection(position, playerPosition);
            skillAction.TargetDirection(currDirection);

            pc.Indicators.ShowArea(
                AreaIndicatorId,
                ((AOEHit)skillAction.Bits[0]).TargetSpaces,
                BattleField.Origin);
        }
    }

    private class MonsoonSlow : Buff
    {
        private readonly float slowPercent;
        private int roundsRemaining;
        private Actor afflictedCharacter;

        public override bool IsBuff => false;

        internal MonsoonSlow(float percent, int duration)
        {
            Name = "Slow";
            slowPercent = percent;
            roundsRemaining = duration;
        }

        public override void OnApply(Actor actor)
        {
            afflictedCharacter = actor;
            DuelManager.Instance.OnRoundEnd += TickDuration;
        }

        public override bool isType(BuffType type)
        {
            return type == BuffType.MoveSpeedPercent;
        }

        public override float getModifierOfType(BuffType type)
        {
            return type == BuffType.MoveSpeedPercent ? slowPercent : 0f;
        }

        public override void OnRemove()
        {
            DuelManager.Instance.OnRoundEnd -= TickDuration;
        }

        private void TickDuration()
        {
            roundsRemaining--;
            if (roundsRemaining <= 0)
            {
                afflictedCharacter.RemoveBuff(this);
            }
        }
    }
}
