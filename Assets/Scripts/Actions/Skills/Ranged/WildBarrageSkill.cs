using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class WildBarrageSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip NotEmpoweredAnim1;
    [SerializeField] public AnimationClip NotEmpoweredAnim2;
    [SerializeField] public AnimationCurve NotEmpoweredBlendCurve;
    [SerializeField] public AnimationClip EmpoweredAnim;
    [SerializeField] public VisualEffect EmpoweredSlashEffect;
    [SerializeField] public GameObject Bullet;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Wild Barrage";

    private int Stacks => ActualStacks + GhostStacks;
    private int ActualStacks;
    private int GhostStacks;

    public bool IsEmpowered => Stacks >= 3;

    public void AddStack()
    {
        ActualStacks++;
    }

    public void ClearGhostStacks()
    {
        GhostStacks = 0;
    }

    public void AddGhostStack()
    {
        GhostStacks++;
    }

    public void RemoveGhostStack()
    {
        GhostStacks--;
    }
    private bool subscribed = false;
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        if (!subscribed)
        {
            Weapon.Owner.OnTurnStart += ClearGhostStacks;
            subscribed = true;
        }
        bool b = IsEmpowered;
        return new WildBarrage(Weapon, this, b);
    }

    private class WildBarrage : WeaponAction, SingleTarget, InstantResolution, DisplayableNumber
    {
        private readonly WildBarrageSkill skillObj;
        public bool isEmpowered; 
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: isEmpowered ? 1 : 2, stm: isEmpowered ? 5 : 10);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.WeaponInfo.Range;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        private float damage => 0.3f * Weapon.ATK;
        public int DisplayedInt => skillObj.Stacks;
        public Color DisplayColor => new Color(0.15f, 2f, 0.35f, 1f);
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

            SingleTargetHit hb1 = new SingleTargetHit()
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = damage,
                Range = TargetRange,
                Target = Target,
            };

            SingleTargetHit hb2 = new SingleTargetHit()
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = damage,
                Range = TargetRange,
                Target = Target,
            };

            _bits.Add(hb1);
            _bits.Add(hb2);
        }

        public WildBarrage(IWeapon wObj, WildBarrageSkill skObj, bool empowered)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
            isEmpowered = empowered;
        }
        public void InstantResolve()
        {
            skillObj.AddGhostStack();
        }

        public void Undo()
        {
            skillObj.RemoveGhostStack();
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.ConsumeSTM(Cost.Stamina);
                ActionUser.FaceTransform(Target.ObjectTransform);               

                skillObj.AddStack();

                if (isEmpowered)
                {
                    ActionUser.CharAnimator.PlayAnim(skillObj.EmpoweredAnim);

                    skillObj.EmpoweredSlashEffect.Play();
                    skillObj.EmpoweredSlashEffect.transform.position = ActionUser.GetModelCenter();

                    yield return new WaitForSeconds(0.1f);
                    SingleTargetHit h1 = (SingleTargetHit) Bits[0];
                    DuelManager.Instance.DispatchCoroutine(BulletCoroutine(h1));

                    yield return new WaitForSeconds(0.3f);
                    SingleTargetHit h2 = (SingleTargetHit) Bits[1];
                    DuelManager.Instance.DispatchCoroutine(BulletCoroutine(h2));

                }
                else
                {
                    ActionUser.CharAnimator.PlayAnim(skillObj.NotEmpoweredAnim1);
                    SingleTargetHit h1 = (SingleTargetHit) Bits[0];
                    yield return new WaitForSeconds(0.25f);
                    ActionUser.CharAnimator.PlayAnim(skillObj.NotEmpoweredAnim2, 0.375f, skillObj.NotEmpoweredBlendCurve);
                    yield return new WaitForSeconds(0.1f);
                    DuelManager.Instance.DispatchCoroutine(BulletCoroutine(h1));
                    
                    yield return new WaitForSeconds(0.4f);

                    SingleTargetHit h2 = (SingleTargetHit) Bits[1];
                    DuelManager.Instance.DispatchCoroutine(BulletCoroutine(h2));
                }

                
                yield return new WaitForSeconds(0.8f);

            }
        }

        private IEnumerator BulletCoroutine(SingleTargetHit sth)
        {
            GameObject bullet = Instantiate(skillObj.Bullet);
            Transform t = Target.ObjectTransform;

            float BulletSpeed = 32f;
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
                float step = BulletSpeed * Time.deltaTime;
                bullet.transform.position += direction * step;
                traveled += step;

                yield return null;
            }
            bullet.transform.position = end;
            Destroy(bullet);

            string info;
            sth.Resolve(out info);
            if (info == "hit")
            {
                Weapon.TriggerHitVFX(Target.GetModelCenter());
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        
        public override SimpleAction Copy()
        {
            WildBarrage ret = new WildBarrage(Weapon, skillObj, skillObj.IsEmpowered);
            return ret;
        }

        public override bool isInputComplete => (Target != null);
        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
}
}


