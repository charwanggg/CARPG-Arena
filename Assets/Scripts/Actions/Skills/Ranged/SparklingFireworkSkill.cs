using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class SparklingFireworkSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject ExplosionVFX;
    [SerializeField] public GameObject Bullet;
    [SerializeField, Min(0f)] private float BulletInitialSpeed = 8f;
    [SerializeField, Min(0f)] private float BulletAcceleration = 28f;
    [SerializeField, Min(0f)] private float SpiralRadius = 0.75f;
    [SerializeField, Min(0f)] private float SpiralTurns = 2.5f;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Sparking Firework";
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new SparklingFirework(Weapon, SkillToken, this);
    }

    private class SparklingFirework : SkillAction, SingleTarget, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private SparklingFireworkSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 2, stm: 15);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        public float Damage(int ind = 0) => ind == 0 ? Weapon.ATK : 0f;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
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
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = Damage(),
                Range = TargetRange,
                Target = Target
            };
            _bits.Add(hb);
        }
        internal SparklingFirework(IWeapon wObj, GameObject t, SparklingFireworkSkill skObj)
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

                yield return new WaitForSeconds(0.3f);
                yield return BulletCoroutine();

                string info = "";
                IActionBit bit = Bits.ElementAt(0);
                bit.Resolve(out info);

                if (info == "hit")
                {

                    if (Target is Hero heroTarget) {
                        heroTarget.Airborne();
                        heroTarget.Stun(1);
                    }

                    yield return new WaitForSeconds(0.2f);
                    GameObject g = Instantiate(skillObj.ExplosionVFX);
                    g.transform.position = Target.GetModelCenter();
                }              
                
                yield return new WaitForSeconds(0.6f);
            }
        }

        private IEnumerator BulletCoroutine()
        {
            Vector3 end = Target.GetModelCenter();
            Vector3 start = ActionUser.GetProjectileSpawnPoint(end);
            Vector3 displacement = end - start;
            float distance = displacement.magnitude;

            GameObject bullet = Instantiate(skillObj.Bullet);
            bullet.transform.position = start;

            if (distance <= Mathf.Epsilon)
            {
                bullet.transform.position = end;
                Destroy(bullet);
                yield break;
            }

            Vector3 direction = displacement / distance;
            Vector3 spiralRight = Vector3.Cross(direction, Vector3.up);
            if (spiralRight.sqrMagnitude < 0.001f)
            {
                spiralRight = Vector3.Cross(direction, Vector3.right);
            }
            spiralRight.Normalize();
            Vector3 spiralUp = Vector3.Cross(direction, spiralRight).normalized;

            float speed = skillObj.BulletInitialSpeed;
            float traveled = 0f;
            Vector3 previousPosition = start;

            while (traveled < distance)
            {
                speed += skillObj.BulletAcceleration * Time.deltaTime;
                traveled = Mathf.Min(traveled + speed * Time.deltaTime, distance);

                float progress = traveled / distance;
                float angle = progress * skillObj.SpiralTurns * Mathf.PI * 2f;
                float radius = skillObj.SpiralRadius * Mathf.Sin(progress * Mathf.PI);
                Vector3 spiralOffset = (spiralRight * Mathf.Cos(angle)
                    + spiralUp * Mathf.Sin(angle)) * radius;
                Vector3 nextPosition = Vector3.Lerp(start, end, progress) + spiralOffset;
                Vector3 velocity = nextPosition - previousPosition;

                bullet.transform.position = nextPosition;
                if (velocity.sqrMagnitude > 0.0001f)
                {
                    bullet.transform.forward = velocity.normalized;
                }
                previousPosition = nextPosition;

                yield return null;
            }

            bullet.transform.position = end;
            Destroy(bullet);

           
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public override SimpleAction Copy()
        {
            SparklingFirework ret = new SparklingFirework(Weapon, Token, skillObj);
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


