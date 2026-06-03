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
    [SerializeField] public AnimationData animData;
    [SerializeField] public GameObject ColdballPrefab;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Coldball";
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new Coldball(weaponObj, SkillToken, this);
    }

    private class Coldball : SimpleAction, SingleTarget
    {
        private ColdballSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => weaponObj.WeaponInfo.baActionCount;
        public override int STMCost => 25;
        public override int TargetRange => weaponObj.Range;
        private float damage => 1.2f * weaponObj.AD; 
        public override bool IsAttack => true;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("You throw a cold ball at an enemy. On-hit, delay the target by 2.");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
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
        internal Coldball(IWeapon wObj, GameObject t, ColdballSkill skObj)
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

                yield return new WaitForSeconds(0.8f);
                IActionBit bit = Bits.ElementAt(0);

                GameObject coldballObj = Instantiate(skillObj.ColdballPrefab);

                Transform arrow = coldballObj.transform;
                Vector3 start = weaponObj.ObjectTransform.position;
                Vector3 end   = BattleField.Instance.BoardToWorldSpace(Target.BoardPosition) + Vector3.up * 1f;
                float arcHeight = 0.5f;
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
                Destroy(coldballObj);

                bit.Resolve(out info);
                if (info == "hit")
                {
                    weaponObj.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                    if (Target is IActor tc)
                    {
                        DuelManager.Instance.Delay(tc, 2);
                    }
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
            Coldball ret = new Coldball(weaponObj, Token, skillObj);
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

