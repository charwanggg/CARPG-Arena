using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class GrandArcSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public GameObject ArrowPrefab;
    [SerializeField] public GameObject EmpoweredArrowPrefab;
    [SerializeField] public GameObject SkillToken;

    public string SkillName => "Grand Arc";
    void Awake()
    {

    }
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new GrandArc(weaponObj, this);
    }

    private class GrandArc : SimpleAction, SingleTarget
    {
        private GrandArcSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => weaponObj.WeaponInfo.baActionCount;
        public override int STMCost => 20;
        public override int TargetRange => weaponObj.Range;
        public override bool IsAttack => true;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        private float damage => weaponObj.AD * 1.25f;
        public override IActor Actor { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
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
            IHitBit hb = new SingleTargetHit()
            {
                Actor = Actor,
                Damage = damage,
                Range = TargetRange,
                Target = Target
            };       
            _bits.Add(hb);     
        }
        internal GrandArc(IWeapon wObj, GrandArcSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));
                
                int minX = Mathf.Min(Actor.BoardPosition.x, Target.BoardPosition.x);
                int maxX = Mathf.Max(Actor.BoardPosition.x, Target.BoardPosition.x);
                int minY = Mathf.Min(Actor.BoardPosition.y, Target.BoardPosition.y);
                int maxY = Mathf.Max(Actor.BoardPosition.y, Target.BoardPosition.y);
                
                int inBetweenUnits = 0;
                for (int i = minX; i <= maxX; i++)
                {
                    for (int j = minY; j <= maxY; j++)
                    {
                        if (BattleField.Instance.SpaceAt(i, j).onThisSpace != null)
                        {
                            inBetweenUnits++;
                        }
                    }
                }

                bool empowered = inBetweenUnits == 3;
                yield return new WaitForSeconds(0.7f);

                GameObject arrowObj;
                if (empowered)
                {
                    arrowObj = Instantiate(skillObj.EmpoweredArrowPrefab);
                    ((SingleTargetHit) Bits.ElementAt(0)).TrueStrike = 0.2f;
                } 
                else
                {
                    arrowObj = Instantiate(skillObj.ArrowPrefab);
                }
                Transform arrow = arrowObj.transform;
                Vector3 start = BattleField.Instance.BoardToWorldSpace(Actor.BoardPosition) + Vector3.up * 1f;
                Vector3 end   = BattleField.Instance.BoardToWorldSpace(Target.BoardPosition) + Vector3.up * 1f;
                float arcHeight = 7f;
                float gravity = -35;
                arrow.position = start;

                // Determine the peak height relative to the higher point
                float maxYy = Mathf.Max(start.y, end.y) + arcHeight;

                // Solve vertical velocity needed to reach peak
                float initialVy = Mathf.Sqrt(-2f * gravity * (maxYy - start.y));

                // Time to reach peak
                float timeToPeak = -initialVy / gravity;

                // Time from peak to end
                float timeFromPeakToEnd = Mathf.Sqrt(2f * (maxYy - end.y) / -gravity);

                float totalTime = timeToPeak + timeFromPeakToEnd;

                // Solve horizontal velocity (constant)
                Vector3 horizontalDisplacement = new Vector3(
                    end.x - start.x,
                    0f,
                    end.z - start.z
                );

                Vector3 horizontalVelocity = horizontalDisplacement / totalTime;

                // Combine velocities
                Vector3 velocity = new Vector3(
                    horizontalVelocity.x,
                    initialVy,
                    horizontalVelocity.z
                );

                float elapsed = 0f;

                while (elapsed < totalTime)
                {
                    float dt = Time.deltaTime;
                    elapsed += dt;

                    // Update position using kinematics
                    velocity.y += gravity * dt;

                    arrow.position += velocity * dt;

                    // Rotate to align with velocity direction
                    if (velocity.sqrMagnitude > 0.0001f)
                    {
                        arrow.rotation = Quaternion.LookRotation(velocity.normalized);
                    }

                    yield return null;
                }

                // Snap exactly to end position
                arrow.position = end;
                string info;
                Bits.ElementAt(0).Resolve(out info);
                Destroy(arrowObj);
               
                
                if (info == "hit")
                {
                    if (Target is Hero h && empowered)
                    {
                        h.ChangeActionCount(-1);
                    } 
                    weaponObj.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                }
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        
        public override SimpleAction Copy()
        {
            GrandArc ret = new GrandArc(weaponObj, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public override bool isInputComplete => (Target != null);

        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
        public override void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }
}

