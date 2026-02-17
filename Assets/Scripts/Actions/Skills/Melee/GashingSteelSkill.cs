using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class GashingSteelSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Gashing Steel";
    public float stacks { get; private set; }
    void Awake()
    {
        //SlashVFX.enabled = false;
    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new GashingSteel(weaponObj, SkillToken, this);
    }

    private class GashingSteel : IAction, SingleTarget
    {
        private GashingSteelSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 3;
        private float damage => weaponObj.ATK * 1.5f;
        public int TargetRange => weaponObj.WeaponInfo.Range;
        public int STMCost => 20;
        public bool IsAttack => true;
        public string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public ICharacter Actor { get; private set; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public List<IActionBit> Bits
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
                Range = new Vector2Int(TargetRange, TargetRange),
                Target = Target
            };
            _bits.Add(hb);
        }
        internal GashingSteel(IWeapon wObj, GameObject t, GashingSteelSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }

        public IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(skillObj.animClip);
                
                yield return new WaitForSeconds(1.0f);
                skillObj.SlashVFX.enabled = true;
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                
                string info = "";
                IActionBit bit = Bits.ElementAt(0);
                bit.Resolve(out info);
                if (info == "hit")
                {
                    Bleed b = new Bleed(0.05f, 2);
                    if (Target is ICharacter c)
                    {
                        c.ReceiveBuff(b);
                    }
                    
                }
                skillObj.HitVFX.enabled = true;
                skillObj.HitVFX.Play();
                skillObj.HitVFX.transform.position = ((SingleTargetHit)bit).Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                // yield return new WaitForSeconds(1f);
                // skillObj.SlashVFX.Stop();
                // skillObj.HitVFX.Stop();
            }
        }

        public void TargetCharacter(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public IAction Copy()
        {
            GashingSteel ret = new GashingSteel(weaponObj, Token, skillObj);
            ret.TargetCharacter(Target);
            return ret;
        }
        public bool isInputComplete => (Target != null);
        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTarget(this);
        }
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }
    private class Bleed : IBuff, ITriggeredEvent
    {
        public GameObject Icon { get; }
        public bool isType(BuffType t)
        {
            return false;
        }
        public float getModifierOfType(BuffType t)
        {
            return 0f;
        }
        public bool IsBuff => false;
        private int roundsRemaining;
        private float maxHPdamage;
        private int duration;
        private ICharacter afflictedCharacter;
        public Bleed(float d, int dur)
        {
            maxHPdamage = d;
            duration = dur;
            roundsRemaining = duration;
        }
        public void OnApply(ICharacter c)
        {
            afflictedCharacter = c;
            c.OnTurnStart += OnTrigger;
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
            Debug.Log("Bleed Applied");
        }
        public void Remove()
        {
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            afflictedCharacter.OnTurnStart -= OnTrigger;
        }

        public void OnTrigger()
        {
            DuelManager.Instance.QueueTurnEvent(EventCoroutine);
        }
        private void DurationTickDown()
        {
            roundsRemaining--;
            Debug.Log("Bleed Round Ticks Down");
            if (roundsRemaining <= 0)
            {
                Remove();
                Debug.Log("Bleed Removed");
            }
        }
        
        public IEnumerator EventCoroutine
        {
            get
            {
                yield return new WaitForSeconds(0.5f);
                afflictedCharacter.TakeDamage((int)(maxHPdamage * afflictedCharacter.MaxHealth));
                yield return new WaitForSeconds(1f);
            }
        }

        
    }
}
