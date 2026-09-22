using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class ShotVolleySkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject Bullet;
    [SerializeField] public GameObject BulletExplosionVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Shot Volley";
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new ShotVolley(Weapon, this);
    }

    private class ShotVolley : WeaponAction, SingleTarget, IDamaging
    {
        private ShotVolleySkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 3, stm: 25);
        public override bool IsAttack => true;
        public override int TargetRange => 3;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        public float Damage(int ind = 0) => ind == 0 ? Weapon.ATK * 0.3f : 0f;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine(ActionUser.Name + " " + ActionName + " | " + Cost.ActionCount + "A | " + (Damage() * 100f).ToString("0") + "% ATK per hit");
                desc.AppendLine("Hits: 2. Range: 3. If target is within Range 3/2/1 deal 1/2/3x damage.");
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
                Range = 3,
                Target = Target
            };
            _bits.Add(hb);

            IHitBit hb2 = new SingleTargetHit()
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = Damage(),
                Range = 3,
                Target = Target
            };
            _bits.Add(hb2);
            
        }
        internal ShotVolley(IWeapon wObj, ShotVolleySkill skObj)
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
                ActionUser.FaceTransform(Target.ObjectTransform);

                int range = BattleField.Instance.DistanceBetween(ActionUser, Target);

                float multiplier = 4 - range;

                yield return new WaitForSeconds(0.3f);

                for (int i = 0; i < 2; i++)
                {
                    ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                    yield return new WaitForSeconds(0.25f);

                    
                    SingleTargetHit bit = (SingleTargetHit) Bits[i];
                    bit.Damage *= multiplier;

                    // Shoot 6 bullets in a cone
                    Vector3 start = ActionUser.GetProjectileSpawnPoint(Target.ObjectTransform.position);
                    Vector3 end = Target.ObjectTransform.position;
                    end.y = start.y;

                    Vector3 centerDirection = (end - start).normalized;
                    float hitDistance = Vector3.Distance(ActionUser.ObjectTransform.position, Target.ObjectTransform.position);
                    int hitCount = 8 - (range * 2);

                    float spreadDegree = 4f;

                    for (int bulletIndex = 0; bulletIndex < 6; bulletIndex++)
                    {
                        float centerOffset = bulletIndex - 2.5f;
                        Vector3 direction = Quaternion.AngleAxis(centerOffset * spreadDegree, Vector3.up) * centerDirection;
                        bool connects = bulletIndex >= 3 - (hitCount / 2) && bulletIndex < 3 + (hitCount / 2);
                        float bulletDistance = connects ? hitDistance - 1f : hitDistance + 5f;
                        SingleTargetHit bulletBit = centerOffset == 0.5f ? bit : null;

                        DuelManager.Instance.DispatchCoroutine(BulletCoroutine(direction, bulletDistance, connects, bulletBit));
                    }

                    yield return new WaitForSeconds(0.1f);
                }
                
                yield return new WaitForSeconds(0.25f);

                foreach (IActionBit bit in Bits)
                {
                    
                    yield return new WaitForSeconds(0.25f);
                }

                yield return new WaitForSeconds(1f);
            }
        }

        private IEnumerator BulletCoroutine(Vector3 direction, float distance, bool connect, SingleTargetHit bit = null)
        {
            GameObject bullet = Instantiate(skillObj.Bullet, ActionUser.ObjectTransform);
            Transform t = Target.ObjectTransform;

            float BulletSpeed = 20f;
            Vector3 start = ActionUser.GetProjectileSpawnPoint(t.position);
            Vector3 end = start + distance * direction.normalized;
            end.y = start.y;

            bullet.transform.position = start;
            bullet.transform.forward = direction;

            float traveled = 0f;

            while (traveled < distance)
            {
                float step = BulletSpeed * Time.deltaTime;
                bullet.transform.position += direction * step;
                traveled += step;

                yield return null;
            }
            bullet.transform.position = end;
            if (connect)
            {
                Instantiate(skillObj.BulletExplosionVFX, bullet.transform.position, Quaternion.identity);
            }

            if (bit != null)
            {
                
                string info;
                bit.Resolve(out info);
                if (info == "hit")
                {
                    //Weapon.TriggerHitVFX(Target.GetModelCenter());
                }

            }
            Destroy(bullet);
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        
        public override SimpleAction Copy()
        {
            ShotVolley ret = new ShotVolley(Weapon, skillObj);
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


