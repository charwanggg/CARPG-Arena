using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.VFX;

public class InfernoSpell : MonoBehaviour, ISpellObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject ProjectilePrefab;
    [SerializeField] public VisualEffect ExplosionVFX;
    [SerializeField] public VisualEffect BurnVFX;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    public string SkillName => skillData.DisplayName;
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new Inferno(Weapon, this);
    }

    private class Inferno : SpellAction, SingleTarget
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private InfernoSpell skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: Weapon.xA, stm: 15);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public override float Damage(int ind = 0) => ind == 0 ? Weapon.AD : 0f;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override string Description => SkillData.ParseDescriptionAction(this, skillObj.skillData);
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
        internal Inferno(IWeapon wObj, InfernoSpell skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
            SourceSkill = skObj;
        }

        private float BulletSpeed = 30f;
        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ApplySpellChargeEffect();

                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                
                Transform t = ((SingleTargetHit)Bits[0]).Target.ObjectTransform;
                ActionUser.FaceTransform(t);
                
                yield return new WaitForSeconds(0.4f);
                GameObject bullet = Instantiate(skillObj.ProjectilePrefab, ActionUser.ObjectTransform);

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
                if (info == "hit")
                {
                    skillObj.ExplosionVFX.transform.position = end;
                    skillObj.ExplosionVFX.Play();
                }
            
                Destroy(bullet);

                ActionUser.OnHit -= handler;

                yield return new WaitForSeconds(0.5f);
            }
        }

        private Action<IHitBit, ITargetable> handler;
        public override void ApplySpellChargeEffect()
        {
            handler = null;
            handler = (hit, target) =>
            {
                if (target is Actor a)
                {
                    a.ReceiveBuff(new InfernoBurn(0.08f * (1 + SpellEffectiveness), 2, skillObj.BurnVFX));
                    DuelManager.Instance.DispatchCoroutine(BurnApplication(a));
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
            Inferno ret = new Inferno(Weapon, skillObj);
            return ret;
        }

        public override bool isInputComplete => (Target != null);
        public override IInputHandler GetInputHandler()
        {
            return new SpellInput(this);
        }
        public IEnumerator BurnApplication(Actor BurnedTarget)
        {
            yield return new WaitForSeconds(0.25f);
            skillObj.BurnVFX.transform.position = BurnedTarget.ObjectTransform.position + Vector3.up * 1.4f;
            skillObj.BurnVFX.Play();
        }
    }
}

public class InfernoBurn : Buff, EventOnActor
{
    public override bool IsUnique => true;
    private float MaxHPDamage;
    private VisualEffect BurnVFX;
    public override bool IsBuff => false;
    public Actor ActionUser => AfflictedCharacter;

    public InfernoBurn(float maxHP, int rounds, VisualEffect burn)
    {
        Name = "Burn";
        MaxHPDamage = maxHP;
        Duration = BattleDuration.Rounds(rounds);
        BurnVFX = burn;
    }

    Action triggerHandler;

    public override void OnApply(Actor c)
    {
        AfflictedCharacter = c;

        triggerHandler = () =>
        {
            DuelManager.Instance.AddRoundEndResolvable(this);
        };

        DuelManager.Instance.OnRoundEnd += triggerHandler;
        
        Debug.Log("Burn Applied");
    }

    public override void OnRemove()
    {
        DuelManager.Instance.OnRoundEnd -= triggerHandler;
    }

    public IEnumerator ResolveCoroutine
    {
        get
        {
            yield return new WaitForSeconds(0.5f);
            BurnVFX.transform.position = AfflictedCharacter.ObjectTransform.position + Vector3.up * 1.4f;
            BurnVFX.Play();
            Debug.Log("Burn Damage " + MaxHPDamage + " " + (MaxHPDamage * AfflictedCharacter.MaxHP) + " " + (int)(MaxHPDamage * AfflictedCharacter.MaxHP));
            AfflictedCharacter.TakeFinalDamage((int)(MaxHPDamage * AfflictedCharacter.MaxHP));
            yield return new WaitForSeconds(1f);
        }
    }

}

