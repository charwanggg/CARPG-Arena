using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class HeavyBallisticsSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject Bullet;
    [SerializeField] public GameObject Explosion;
    [SerializeField] public GameObject SkillToken;
    [SerializeField] public GameObject chargeUp;
    public string SkillName => "Heavy Ballistics";

    void Awake()
    {
        
    }

    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new HeavyBallistics(Weapon, this);
    }

    private class HeavyBallistics : WeaponAction, SingleTarget, IDamaging
    {
        private HeavyBallisticsSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 2, stm: 25);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        public float Damage(int ind = 0) => ind == 0 ? Weapon.AD * 1.5f : 0f;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                //desc.AppendLine(ActionUser.Name + " " + Name + " | " + Cost.ActionCount + "A | " + (damage * 100f).ToString("0") + "% ATK per hit");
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
        public HeavyBallistics(IWeapon wObj, HeavyBallisticsSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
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
                Target = Target,
                NegationPen = 0.5f
            };
            _bits.Add(hb);
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                Transform t = Target.ObjectTransform;
                ActionUser.FaceTransform(t);

                Instantiate(skillObj.chargeUp, ActionUser.GetProjectileSpawnPoint(t.position), Quaternion.LookRotation(t.position - ActionUser.ObjectTransform.position));


                yield return new WaitForSeconds(0.9f);

                GameObject bullet = Instantiate(skillObj.Bullet);

                SingleTargetHit hb = (SingleTargetHit) Bits[0];
                float BulletSpeed = 20f;

                Vector3 dir = (t.position - ActionUser.ObjectTransform.position).normalized;
                Vector3 start = ActionUser.GetProjectileSpawnPoint(t.position);
                
                Vector3 end = t.position - dir * 1f;
                end.y = start.y;

                bullet.transform.position = start - dir * 5f;

                Vector3 direction = (end - start).normalized;
                bullet.transform.forward = -direction;
                
                float distance = Vector3.Distance(start, end);
                float traveled = 0f;
                
                yield return null;

                 bullet.transform.position = start;
                

                while (traveled < distance)
                {
                    float step = BulletSpeed * Time.deltaTime;
                    bullet.transform.position += direction * step;
                    bullet.transform.Rotate(new Vector3 (0, 0, 360 * Time.deltaTime));
                    traveled += step;

                    yield return null;
                }
                bullet.transform.position = end;

                

                string info;
                hb.Resolve(out info);

                if (info == "hit")
                {
                    Weapon.TriggerHitVFX(hb.Target.GetModelCenter());
                }

                if (info != "dodge")
                {
                    GameObject explosion = Instantiate(skillObj.Explosion);
                    explosion.transform.position = end;
                }
               
                bullet.GetComponent<HeavyBallisticsBullet>().HideBullet();

                yield return new WaitForSeconds(0.1f);
            }
        }
        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
        public override SimpleAction Copy()
        {
            return new HeavyBallistics(Weapon, skillObj);
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        public override bool isInputComplete => Target != null;
    }
}


