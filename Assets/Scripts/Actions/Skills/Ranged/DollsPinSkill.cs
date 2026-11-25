using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class DollsPinSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject Bullet;
    [SerializeField] public BuffVFX immobilizeVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Doll's Pin";
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new DollsPin(Weapon, this);
    }

    private class DollsPin : SkillAction, SingleTarget, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private DollsPinSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 3, stm: 15);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        public float Damage(int ind = 0) => ind == 0 ? Weapon.AD * 1.25f : 0f;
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
                Damage = Damage(),
                Range = TargetRange,
                Target = Target
            };
            _bits.Add(hb);
            
        }
        internal DollsPin(IWeapon wObj, DollsPinSkill skObj)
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
                
                yield return new WaitForSeconds(0.6f);

                GameObject bullet = Instantiate(skillObj.Bullet, ActionUser.ObjectTransform);
                Transform t = Target.ObjectTransform;

                float BulletSpeed = 25f;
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
                
                bullet.transform.GetChild(0).gameObject.SetActive(false);
                DuelManager.Instance.DispatchCoroutine(DestroyBullet(bullet));

                SingleTargetHit bit = (SingleTargetHit) Bits[0];
                string info;
                bit.Resolve(out info);

                if (info == "hit")
                {
                    if (Target is Actor character)
                    {
                        character.ReceiveBuff(new Immobilize(1, skillObj.immobilizeVFX));
                    }
                }
                yield return new WaitForSeconds(0.4f);
            }
        }
        private IEnumerator DestroyBullet(GameObject bullet)
        {
            yield return new WaitForSeconds(0.5f);
            Destroy(bullet);
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        
        public override SimpleAction Copy()
        {
            DollsPin ret = new DollsPin(Weapon, skillObj);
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


