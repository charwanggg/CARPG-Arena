using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.VFX;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class CS_AirPoison : MonoBehaviour, ICharacterSkill
{
    public string Name => "Air Poison";
    public int NumberOfActions => 1;
    [SerializeField] public GameObject Token;
    public VisualEffect vfx;

    void Start()
    {
        vfx.Stop();
    }
    public IAction GetSkillAction(int i, Hero a)
    {
        switch (i)
        {
            case 0: return new AirPoisonAction(a, this);
            default: return new AirPoisonAction(a, this);
        }
    }
    internal class AirPoisonAction : IAction, SingleTarget
    {
        private CS_AirPoison charSkillObj;
        public string Name => "Debuff";
        public string Description => "";
        public int ActionCost => 2;
        public int STMCost => 20;
        public bool IsAttack => false;
        public int TargetRange => 3;
        public ICharacter Actor { get; private set; }
        public ITargetable Target { get; private set; }
        public GameObject Token => charSkillObj.Token;
        private List<IActionBit> _bits;
        public List<IActionBit> Bits
        {
            get
            {   
                _bits = new List<IActionBit>();
                return _bits;
            }
        }
        internal AirPoisonAction(ICharacter a, CS_AirPoison csap)
        {
            charSkillObj = csap;
            Actor = a;
        }


         public IEnumerator ResolveCoroutine
        {
            get
            {
                yield return new WaitForSeconds(0.25f);

                charSkillObj.vfx.Play();
                charSkillObj.vfx.transform.position = Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                AirPoison ap = new AirPoison(2);
                if (Target is ICharacter c)
                {
                    c.ReceiveBuff(ap);
                }
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            if (target is ICharacter c)
            {
                Target = c;
            }
        }

        public bool isInputComplete => Target != null;
        public IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTarget(this);
        }
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
        
        public IAction Copy()
        {
            return null;
        }
    }

    private class AirPoison : Buff, ITriggeredEvent
    {
        public GameObject Icon { get; }
        public override bool isType(BuffType t)
        {
            return false;
        }
        public override float getModifierOfType(BuffType t)
        {
            return 0f;
        }
        public override bool IsBuff => false;
        private int roundsRemaining;
        private float maxHPdamage = 0.07f;
        private float STMConsumeDamage = 0.003f;
        private int duration;
        private ICharacter afflictedCharacter;
        private System.Action<int> STMDamageHandler;
        private System.Action<int> PoisonDamageHandler;
        public AirPoison(int dur)
        {
            duration = dur;
            roundsRemaining = duration;
            STMDamageHandler = (x) => OnSTMTrigger(x);
            PoisonDamageHandler = (x) => OnTrigger();
        }
        public override void OnApply(ICharacter c)
        {
            afflictedCharacter = c;
            c.OnRoundStart += PoisonDamageHandler;
            c.OnSTMChanged += STMDamageHandler;
            
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
            Debug.Log("Bleed Applied");
        }
        public override void OnRemove()
        {
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            afflictedCharacter.OnRoundStart -= PoisonDamageHandler;
            afflictedCharacter.OnSTMChanged -= STMDamageHandler;
        }

        public override void OnTrigger()
        {
            DuelManager.Instance.QueueTurnEvent(EventCoroutine);
        }

        public void OnSTMTrigger(int stm)
        {
            
            lastSTM = -1 * stm;
            DuelManager.Instance.QueueTurnEvent(EventCoroutineSTM);
        }
        private void DurationTickDown()
        {
            roundsRemaining--;
            Debug.Log("Air Poison Round Ticks Down");
            if (roundsRemaining <= 0)
            {
                afflictedCharacter.RemoveBuff(this);
                Debug.Log("Debuff Removed");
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

        private int lastSTM;
        public IEnumerator EventCoroutineSTM 
        {
            get
            {
                Debug.Log("LAST STM ON TRIGGER " + lastSTM);
                int damage = (int) (lastSTM * STMConsumeDamage * afflictedCharacter.MaxHealth);
                lastSTM = 0;
                yield return new WaitForSeconds(0.5f);
                afflictedCharacter.TakeDamage(damage);
                yield return new WaitForSeconds(1f);
            }
        }

        
    }
}
