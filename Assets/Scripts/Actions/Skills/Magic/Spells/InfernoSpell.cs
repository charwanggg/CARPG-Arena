using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.VFX;

public class InfernoSpell : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject ProjectilePrefab;
    [SerializeField] public VisualEffect ExplosionVFX;
    [SerializeField] public VisualEffect BurnVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Inferno";
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new Inferno(Weapon, SkillToken, this);
    }

    private class Inferno : SpellAction, SingleTarget
    {
        private InfernoSpell skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => Weapon.xA;
        public override int STMCost => 15;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public override int Damage => Weapon.AD;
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
                Damage = Damage,
                Range = TargetRange,
                Target = Target
            };
            _bits.Add(hb);
        }
        internal Inferno(IWeapon wObj, GameObject t, InfernoSpell skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
        }

        private float BulletSpeed = 30f;
        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ApplySpellChargeEffect();

                ActionUser.ConsumeSTM(STMCost);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                
                Transform t = ((SingleTargetHit)Bits[0]).Target.ObjectTransform;
                ActionUser.FaceTransform(t);
                
                yield return new WaitForSeconds(0.4f);
                GameObject bullet = Instantiate(skillObj.ProjectilePrefab, ActionUser.ObjectTransform);

                SingleTargetHit hb = (SingleTargetHit) Bits.ElementAt(0);

                Vector3 start = Weapon.ObjectTransform.position - new Vector3(0, 0.45f, 0);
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
                    //Weapon.TriggerHitVFX(end);
                    skillObj.ExplosionVFX.transform.position = end;
                    skillObj.ExplosionVFX.Play();
                }
            
                Destroy(bullet);

                ActionUser.OnHit -= handler;

                yield return new WaitForSeconds(0.5f);
            }
        }

        private Action<ITargetable> handler;
        public override void ApplySpellChargeEffect()
        {
            handler = null;
            handler = (target) =>
            {
                if (target is Actor a)
                {
                    List<Buff> toRemove = new List<Buff>();
                    foreach (Buff b in a.Buffs)
                    {
                        if (b is InfernoBurn)
                        {
                            toRemove.Add(b);
                        }
                    }
                    foreach (Buff b in toRemove)
                    {
                        a.RemoveBuff(b);
                    }
                    a.ReceiveBuff(new InfernoBurn(0.06f * (1 + SpellEffectiveness), 2, skillObj.BurnVFX));
                    DuelManager.Instance.QueueTurnEvent(BurnApplication(a));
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
            Inferno ret = new Inferno(Weapon, Token, skillObj);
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
    private int duration;
    private int roundsRemaining;
    private float MaxHPDamage;
    private VisualEffect BurnVFX;
    public override bool IsBuff => false;
    public Actor ActionUser => AfflictedCharacter;

    public InfernoBurn(float maxHP, int rounds, VisualEffect burn)
    {
        Name = "Burn";
        MaxHPDamage = maxHP;
        duration = rounds;
        roundsRemaining = rounds;
        BurnVFX = burn;
    }

    Action durationHandler;
    Action triggerHandler;

    public override void OnApply(Actor c)
    {
        AfflictedCharacter = c;

        durationHandler = () =>
        {
            roundsRemaining--;
            if (roundsRemaining <= 0)
            {
                AfflictedCharacter.RemoveBuff(this);
            }
        };

        triggerHandler = () =>
        {
            DuelManager.Instance.AddRoundEndResolvable(this);
        };

        DuelManager.Instance.OnRoundEnd += triggerHandler;
        DuelManager.Instance.OnRoundEnd += durationHandler;
        
        Debug.Log("Burn Applied");
    }

    public override void OnRemove()
    {
        DuelManager.Instance.OnRoundEnd -= triggerHandler;
        DuelManager.Instance.OnRoundEnd -= durationHandler;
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

