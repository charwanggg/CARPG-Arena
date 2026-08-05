using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class CrosscourtSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject BulletPrefab;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Crosscourt";
    void Awake()
    {

    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new Crosscourt(Weapon, SkillToken, this);
    }

    private class Crosscourt : WeaponAction, SingleTarget
    {
        private CrosscourtSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 2;
        public override int STMCost => 25;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        private float damage => Weapon.ATK * 1.3f;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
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
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = damage,
                Range = TargetRange,
                Target = Target,
                IsDeft = true
            };
            _bits.Add(hb);
        }
        internal Crosscourt(IWeapon wObj, GameObject t, CrosscourtSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.ConsumeSTM(STMCost);
                ActionUser.FaceTransform(Target.ObjectTransform);

                yield return new WaitForSeconds(0.3f);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);

                yield return new WaitForSeconds(0.1f);
                IActionBit bit = Bits.ElementAt(0);

                GameObject coldballObj = Instantiate(skillObj.BulletPrefab);

                Transform coldball = coldballObj.transform;
                Vector3 end = Target.GetModelCenter();
                Vector3 start = ActionUser.GetModelCenter();
                
                float arcHeight = 1.5f;
                float gravity = -35;
                coldball.position = start;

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

                    coldball.position += velocity * dt;

                    // Rotate to align with velocity direction
                    if (velocity.sqrMagnitude > 0.0001f)
                    {
                        coldball.rotation = Quaternion.LookRotation(velocity.normalized);
                    }

                    yield return null;
                }

                // Snap exactly to end position
                coldball.position = end;
                string info;
                Destroy(coldballObj);

                bit.Resolve(out info);
                if (info == "hit")
                {
                    Weapon.TriggerHitVFX(Target.GetModelCenter());
                }

                yield return new WaitForSeconds(0.2f);
            }
        }
        private bool IsValidTarget(ITargetable target)
        {
            if (target == null)
            {
                return false;
            }

            return IsValidTargetPosition(target.BoardPosition);
        }

        public bool IsValidTargetPosition(Vector2Int targetPosition)
        {
            Vector2Int actorPosition = ActionUser.ghost.BoardPosition;
            Vector2Int delta = targetPosition - actorPosition;
            bool isStraightLine = delta.x == 0 || delta.y == 0 || delta.x + delta.y == 0;

            return !isStraightLine
                && BattleField.Distance(actorPosition, targetPosition) > 3
                && BattleField.InRange(TargetRange, actorPosition, targetPosition);
        }
        
        public void TargetTargetable(ITargetable target)
        {
            if (IsValidTarget(target))
            {
                Target = target;
                CreateBits();
            }
            else
            {
                Debug.Log("Invalid Crosscourt target");
                Target = null;
                _bits = null;
            }
        }

        public override SimpleAction Copy()
        {
            Crosscourt ret = new Crosscourt(Weapon, Token, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public override bool isInputComplete => (Target != null);
        public override IInputHandler GetInputHandler()
        {
            return new CrosscourtInput(this);
        }
    }

    private class CrosscourtInput : SingleTargetInput
    {
        private readonly Crosscourt crosscourt;

        public CrosscourtInput(Crosscourt dp) : base (dp as SingleTarget)
        {
            crosscourt = dp;
        }

        public override void InitializeInput()
        {
            HexPlaneIndicator defaultIndicator = (HexPlaneIndicator) pc.im.GetIndicatorOfType("Default", IndicatorType.HexPlane);
            defaultIndicator.Reset();

            Vector2Int origin = crosscourt.ActionUser.ghost.BoardPosition;
            foreach (Vector2Int offset in BattleField.Instance.GetAreaOfEffect(crosscourt.TargetRange))
            {
                Vector2Int targetPosition = origin + offset;
                if (BattleField.Instance.WithinBounds(targetPosition)
                    && crosscourt.IsValidTargetPosition(targetPosition))
                {
                    defaultIndicator.AddIndicator(targetPosition);
                }
            }

            defaultIndicator.Show();
        }
    }
}


