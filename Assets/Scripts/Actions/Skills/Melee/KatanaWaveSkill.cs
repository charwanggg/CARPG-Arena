using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class KatanaWaveSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject defaultWave;
    [SerializeField] public GameObject empoweredWave;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Katana Wave";
    private bool subscribed;
    private int stacks;
    public void Awake()
    {
        subscribed = false;
    }


    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new KatanaWave(weapon, this);
    }

    private void OnOwnerAddAction(SimpleAction action)
    {
        if (action is KatanaWave kw && kw.IsFromSkill(this))
        {
            
        }
    }

    private void OnOwnerRemoveAction(SimpleAction action)
    {
        if (action is KatanaWave kw && kw.IsFromSkill(this))
        {
            
        }
    }

    private class KatanaWave : WeaponAction, SingleTarget
    {
        private KatanaWaveSkill skillObj;
        public bool IsFromSkill(KatanaWaveSkill sk)
        {
            return ReferenceEquals(skillObj, sk);
        }
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 1;
        public override int STMCost => 15;
        public override bool IsAttack => true;
        public override int TargetRange => 3;
        private float damage => Weapon.ATK * 0.5f;
        private float enhancedDamage => Weapon.ATK * 0.8f;
        public bool isEmpowered;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }

        private List<IActionBit> _bits;

        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Describe what the skill does.");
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

                IHitBit hb = new SingleTargetHit()
                {
                    ActionUser = ActionUser,
                    Damage = damage,
                    Weapon = Weapon,
                    Range = TargetRange,
                    Target = this.Target,
                };

                return _bits;
            }
        }

        private void CreateBits()
        {
            _bits = new List<IActionBit>();
            // Add hit, move, heal, status, or other action bits here.
        }

        internal KatanaWave(IWeapon weapon, KatanaWaveSkill skill)
        {
            ActionUser = weapon.Owner;
            Weapon = weapon;
            Owner = weapon.Owner;
            skillObj = skill;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.ConsumeSTM(STMCost);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                ActionUser.FaceTransform(Target.ObjectTransform);

                yield return new WaitForSeconds(0.25f);

                GameObject bullet = Instantiate(skillObj.defaultWave);

                float bulletSpeed = 30f;

                SingleTargetHit hb = (SingleTargetHit) Bits.ElementAt(0);
                Transform t = Target.ObjectTransform;

                Vector3 start = ActionUser.GetProjectileSpawnPoint(t.position);
                Vector3 end = t.position;
                end.y = start.y;

                bullet.transform.position = start;

                Vector3 direction = (end - start).normalized;
                bullet.transform.forward = direction;
                
                float distance = Vector3.Distance(start, end);
                float traveled = 0f;

                while (traveled < distance)
                {
                    float step = bulletSpeed * Time.deltaTime;
                    bullet.transform.position += direction * step;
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
                Destroy(bullet);

                
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public override SimpleAction Copy()
        {
            KatanaWave copy = new KatanaWave(Weapon, skillObj);
            copy.TargetTargetable(Target);
            return copy;
        }

        public override bool isInputComplete => Target != null;

        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
    }
}
