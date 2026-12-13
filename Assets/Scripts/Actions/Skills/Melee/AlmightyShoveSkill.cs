using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.VFX;

public class AlmightyShoveSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject pushVFX;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    [SerializeField] public AnimationCurve pushCurve;
    public string SkillName => skillData.DisplayName;
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new AlmightyShove(Weapon, this);
    }

    public class AlmightyShove : SkillAction, SingleTarget, IDamaging, IActionCandidateSource
    {
        public override IChoiceCodec ChoiceCodec => AlmightyShoveCodec.Instance;

        private AlmightyShoveSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 2, stm: 20);
        public override bool IsAttack => false;
        public override int TargetRange => 1;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        public float Damage(int ind = 0)
        {
            return ind switch
            {
                0 => 10f + (Target != null ? 0.06f * Target.MaxHP : 0f),
                1 => Target != null ? 0.04f * Target.MaxHP : 0f,
                _ => 0f,
            };
        }
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private Vector2Int targetStarting;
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
        private void CreateBits()
        {
            
            _bits = new List<IActionBit>();
            
            if (Target != null)
            {
                for (int i = 0; i < pushDistance; i++)
                {
                    Vector2Int starting = targetStarting + i * pushDirection;
                    _bits.Add(new MoveBit(Target, starting, starting + pushDirection));
                }
            }

        }
        internal AlmightyShove(IWeapon wObj, AlmightyShoveSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
            SourceSkill = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.FaceTransform(Target.ObjectTransform);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);

                yield return new WaitForSeconds(0.4f);

                if (BattleField.InRange(1, ActionUser.BoardPosition, Target.BoardPosition))
                {
                    Transform tr = Target.ObjectTransform;
                    Instantiate(skillObj.pushVFX, ActionUser.GetProjectileSpawnPoint(tr.position), 
                        Quaternion.LookRotation(tr.position - ActionUser.ObjectTransform.position));
                    yield return new WaitForSeconds(0.1f);

                    if (Target is Actor targetChar)
                    {
                        targetChar.TakeDamageMitigated(Damage());
                    }
                

                    //Main Push loop
                    float tperBit = 1f / Bits.Count;

                    float elapsed = 0f;
                    float duration = 0.8f;
                    
                    float nextT = tperBit;
                    int currBitInd = 0;
                    MoveBit currBit = (MoveBit) Bits[currBitInd];;
                    bool resolveNextIter = true;

                    Vector3 start = Target.ObjectTransform.position;
                    Vector3 end = Target.ObjectTransform.position;

                    while (elapsed < duration)
                    {
                        if (resolveNextIter)
                        {
                            resolveNextIter = false;
                            string info;
                            currBit.Resolve(out info);
                            if (info == "fail")
                            {
                                if (BattleField.Instance.SpaceAt(currBit.destination).terrainOnThisSpace != null
                                && currBitInd >= 1
                                ) {
                                    if (Target is Actor a)
                                    {
                                        a.TakeDamageMitigated(Damage(1));
                                    }
                
                                }
                                break;
                            }
                            start = Target.ObjectTransform.position;
                            end = BattleField.Instance.BoardToWorldSpace(currBit.destination);
                        }
                        float t = elapsed / duration;
                        t = skillObj.pushCurve.Evaluate(t);

                        float movementT = (t - nextT + tperBit) / tperBit;

                        Target.ObjectTransform.position = Vector3.Lerp(start, end, movementT);

                        if (t > nextT)
                        {
                            currBitInd++;
                            Debug.Log("currBitInd " + currBitInd);
                            currBit = (MoveBit) Bits[currBitInd];
                            nextT += tperBit;
                            resolveNextIter = true;
                        }
                        elapsed += Time.deltaTime;
                        yield return null;
                    }
                }
                else
                {
                    Debug.Log("Out of Range");
                }
                yield return new WaitForSeconds(0.5f);
            }
        }
        public Vector2Int pushDirection {get; private set; }
        public int pushDistance {get; private set; }
        public void TargetTargetable(ITargetable target)
        {
            if (target == null ||
                !BattleField.InRange(TargetRange, ActionUser.ghost.BoardPosition, target.BoardPosition))
            {
                Target = null;
                pushDistance = 0;
                _bits = null;
                return;
            }

            Target = target;
            targetStarting = target.BoardPosition;
            pushDirection = Target.BoardPosition - ActionUser.ghost.BoardPosition;
            pushDistance = 0;
            _bits = null;
        }

        public void SetPushDistance(int dist)
        {
            if (Target == null || dist < 1 || dist > 3 ||
                !BattleField.Instance.WithinBounds(Target.BoardPosition + pushDirection * dist))
            {
                pushDistance = 0;
                _bits = null;
                return;
            }

            pushDistance = dist;
            _bits = null;
        }

        public IEnumerable<SimpleAction> GenerateCandidates(ActionPlanningContext context)
        {
            Actor actor = context.Actor ?? ActionUser;
            if (actor == null || BattleField.Instance == null) yield break;

            foreach (ITargetable target in ActionCandidateGenerator.EnumerateTargets(
                         actor,
                         actor.ghost.BoardPosition,
                         TargetRange,
                         ((SingleTarget)this).TargetType))
            {
                for (int distance = 1; distance <= 3; distance++)
                {
                    AlmightyShove candidate = (AlmightyShove)Copy();
                    candidate.TargetTargetable(target);
                    candidate.SetPushDistance(distance);
                    if (candidate.isInputComplete)
                    {
                        yield return candidate;
                    }
                }
            }
        }
        
        public override SimpleAction Copy()
        {
            AlmightyShove ret = new AlmightyShove(Weapon, skillObj);
            return ret;
        }
        public override bool isInputComplete => Target != null && pushDistance > 0;

        public override IInputHandler GetInputHandler()
        {
            return new AlmightyShoveInput(this);
        }
    }

    private sealed class AlmightyShoveCodec : IChoiceCodec
    {
        public static readonly AlmightyShoveCodec Instance = new AlmightyShoveCodec();

        public void Write(SimpleAction action, BinaryWriter writer)
        {
            if (action is not AlmightyShove shove || !shove.isInputComplete)
                throw new InvalidDataException("Almighty Shove choice is incomplete");

            SingleTargetCodec.Instance.Write(shove, writer);
            writer.Write((byte)shove.pushDistance);
        }

        public void ReadInto(SimpleAction action, BinaryReader reader)
        {
            if (action is not AlmightyShove shove)
                throw new InvalidDataException("Almighty Shove choice requires its skill action");

            SingleTargetCodec.Instance.ReadInto(shove, reader);
            shove.SetPushDistance(reader.ReadByte());
            if (!shove.isInputComplete)
                throw new InvalidDataException("Invalid Almighty Shove push distance");
        }
    }

    public class AlmightyShoveInput : SingleTargetInput, IUndoableInput
    {
        protected AlmightyShove skillAction;
        protected int currentStage;

        private const string PushArrowIndicatorId = "PushArrow";
        private const string ShovePointIndicatorId = "ShoveDot";

        public AlmightyShoveInput(AlmightyShove shove) : base(shove as SingleTarget)
        {
            skillAction = shove;
        }

        public override void SetController(PlayerController c)
        {
            base.SetController(c);

            pc.Indicators.Hide(PushArrowIndicatorId);
            pc.Indicators.Hide(ShovePointIndicatorId);
        }

        public bool canUndo => currentStage == 1;
        public void Undo()
        {
            currentStage--;
            pc.Indicators.Hide(PushArrowIndicatorId);
            pc.Indicators.Hide(ShovePointIndicatorId);
            if (currentTarget != null)
            {
                pc.Indicators.ShowTarget(TargetIndicatorId, currentTarget.BoardPosition);
            }
        }

        public override void OnMouseDown(Vector2 pos)
        {
            if (currentStage == 0)
            {
                base.OnMouseDown(pos);
            }
        }

        
        public override void OnMouseUp(Vector2 pos)
        {   
            if (currentStage == 0)
            {
                if (currentTarget == null) return;

                skillAction.TargetTargetable(currentTarget);
                currentStage++;
                UpdateDotIndicator(pos);
                pc.Indicators.SetTargetPressed(TargetIndicatorId, false);
                pc.Indicators.SetTargetFast(TargetIndicatorId, true);
            }
            else
            {
                int dist = AimPushDistance(pos);
                if (dist <= 0)
                {
                    return;
                }

                AlmightyShove added = (AlmightyShove) skillAction.Copy();
                added.TargetTargetable(skillAction.Target);
                added.SetPushDistance(dist);
                pc.AddAction(added);

                pc.Indicators.ShowTarget(TargetIndicatorId, skillAction.Target.BoardPosition);
                pc.Indicators.SetTargetFast(TargetIndicatorId, false);
                pc.Indicators.Hide(PushArrowIndicatorId);
                pc.Indicators.Hide(ShovePointIndicatorId);
                currentStage = 0;
            }
        }
        public override void OnMouseMove(Vector2 pos)
        {
            if (currentStage == 0)
            {
                base.OnMouseMove(pos);
            }
            else
            {
                UpdateDotIndicator(pos);
                int dist = AimPushDistance(pos);
                Debug.Log(skillAction.pushDirection + " " + skillAction.Target.BoardPosition + skillAction.pushDirection * dist);
                List<Vector2Int> pushPath = new(dist + 1);
                for (int i = 0; i <= dist; i++)
                {
                    pushPath.Add(skillAction.Target.BoardPosition + skillAction.pushDirection * i);
                }

                pc.Indicators.ShowPath(PushArrowIndicatorId, pushPath);
            }
            
        }

        private void UpdateDotIndicator(Vector2 pos)
        {
            int dist = AimPushDistance(pos);
            if (dist <= 0)
            {
                pc.Indicators.Hide(ShovePointIndicatorId);
                return;
            }

            Vector2Int pushDestination = skillAction.Target.BoardPosition
                + skillAction.pushDirection * dist;

            if (BattleField.Instance.SpaceAt(pushDestination) == null)
            {
                pc.Indicators.Hide(ShovePointIndicatorId);
                return;
            }

            pc.Indicators.ShowPoint(ShovePointIndicatorId, pushDestination);
        }

        public override void HideIndicators()
        {
            base.HideIndicators();
            pc?.Indicators.Hide(PushArrowIndicatorId);
            pc?.Indicators.Hide(ShovePointIndicatorId);
        }

        public int AimPushDistance(Vector2 pos)
        {
            Space hoveredSpace = pc.RaycastSpace(pos);
            if (hoveredSpace != null)
            {
                Vector2Int origin = skillAction.Target.BoardPosition;
                int projectedDistance = Vector2.Dot(hoveredSpace.boardPosition - origin, skillAction.pushDirection) > 0
                    ? Mathf.Clamp(BattleField.Distance(origin, hoveredSpace.boardPosition), 0, 3)
                    : 0;
                return projectedDistance;
            }
            return 3;
            
        }
        
    }
}

