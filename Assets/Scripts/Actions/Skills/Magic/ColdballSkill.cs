using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class ColdballSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject ColdballPrefab;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Coldball";
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new Coldball(Weapon, SkillToken, this);
    }

    private class Coldball : SkillAction, SingleTarget, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private ColdballSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: Weapon.xA, stm: 25);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public float Damage(int ind = 0) => ind == 0 ? Weapon.AD * 1.2f : 0f;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("You throw a cold ball at an enemy. On-hit, delay the target by 2.");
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
                Damage = Damage(),
                Range = TargetRange,
                Target = Target
            };
            _bits.Add(hb);
        }
        internal Coldball(IWeapon wObj, GameObject t, ColdballSkill skObj)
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
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                ActionUser.FaceTransform(Target.ObjectTransform);

                yield return new WaitForSeconds(0.5f);
                IActionBit bit = Bits.ElementAt(0);

                GameObject coldballObj = Instantiate(skillObj.ColdballPrefab);

                Transform coldball = coldballObj.transform;
                Vector3 end = Target.GetModelCenter();
                Vector3 start = ActionUser.GetModelCenter();
                
                float arcHeight = 0.5f;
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
                    if (Target is Actor tc)
                    {
                        DuelManager.Instance.Delay(tc, 2);
                    }
                }

                yield return new WaitForSeconds(0.2f);
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public override SimpleAction Copy()
        {
            Coldball ret = new Coldball(Weapon, Token, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }

        public override bool isInputComplete => (Target != null);
        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
}
}


