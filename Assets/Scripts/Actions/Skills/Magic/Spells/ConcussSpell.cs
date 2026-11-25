using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.VFX;

public class ConcussSpell : MonoBehaviour, ISpellObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject ProjectilePrefab;
    [SerializeField] public GameObject StunEffect;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Concuss";
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new Concuss(Weapon, this);
    }

    private class Concuss : SpellAction, SingleTarget
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private ConcussSpell skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: Weapon.xA, stm: 15);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public override float Damage(int ind = 0) => ind == 0 ? Weapon.AD : 0f;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("On-hit, burn the enemy for 6% Max HP every round for 2 rounds.");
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
        internal Concuss(IWeapon wObj, ConcussSpell skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
            SourceSkill = skObj;
        }

        private float BulletSpeed = 20f;
        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ApplySpellChargeEffect();

                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                
                Transform t = ((SingleTargetHit)Bits[0]).Target.ObjectTransform;
                ActionUser.FaceTransform(t);
                
                yield return new WaitForSeconds(0.4f);
                GameObject bullet = Instantiate(skillObj.ProjectilePrefab);

                SingleTargetHit hb = (SingleTargetHit) Bits.ElementAt(0);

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

                string info;
                hb.Resolve(out info);
            
                Destroy(bullet);

                ActionUser.OnHit -= handler;

                yield return new WaitForSeconds(0.5f);
            }
        }
        private Action<IHitBit, ITargetable> handler;
        public override void ApplySpellChargeEffect()
        {
            handler = (hit, target) =>
            {
                if (target is Actor a)
                {
                    a.Stun((int) (1f * (1f + SpellEffectiveness) + 0.01f));
                    Instantiate(skillObj.StunEffect, a.ObjectTransform.position + Vector3.up * 1.4f, Quaternion.identity);
                }

                ActionUser.OnHit -= handler;
            };
            ActionUser.OnHit += handler;
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public override SimpleAction Copy()
        {
            Concuss ret = new Concuss(Weapon, skillObj);
            return ret;
        }

        public override bool isInputComplete => (Target != null);
        public override IInputHandler GetInputHandler()
        {
            return new SpellInput(this);
        }
    }
}

