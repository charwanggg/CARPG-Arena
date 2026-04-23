using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class GalestepSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SpellVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Galestep";
    void Awake()
    {

    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new Galestep(weaponObj, SkillToken, this);
    }

    private class Galestep : IAction
    {
        private GalestepSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 2;
        public int STMCost => 25;
        public int TargetRange => 0;
        public bool IsAttack => false;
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
        private List<IActionBit> _bits;
        public List<IActionBit> Bits
        {
            get
            {
                _bits = new List<IActionBit>();
                return _bits;
            }
        }
        internal Galestep(IWeapon wObj, GameObject t, GalestepSkill skObj)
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
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));
                //NEED VFX
                yield return new WaitForSeconds(0.25f);
                Actor.ReceiveBuff(new GalestepBuff(2, 2));
                yield return new WaitForSeconds(1f);
            }
        }
        public IAction Copy()
        {
            Galestep ret = new Galestep(weaponObj, Token, skillObj);
            return ret;
        }
        public bool isInputComplete => true;
        public IInputHandler GetInputHandler()
        {
            return new ConfirmInput();
        }
        public void HandleInput(PlayerController pc)
        {
        }
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
        
    }
    
    private class GalestepBuff : Buff
    {
        public float MoveSpeedInt { get; private set; }
        public GameObject Icon { get; }
        public override bool isType(BuffType t)
        {
            return t == BuffType.Ghost || t == BuffType.MoveSpeedInt;
        }
        public override float getModifierOfType(BuffType t)
        {
            return t switch
            {
                BuffType.DamageBonus => MoveSpeedInt,
                _ => 0f,
            };
        }

        public override bool IsBuff => true;
        private int roundsRemaining;
        private int duration; //Rounds
        private ICharacter buffedCharacter;
        public GalestepBuff(int moveSpeed, int dur)
        {
            MoveSpeedInt = moveSpeed;
            duration = dur;
            roundsRemaining = duration;
        }
        public override void OnApply(ICharacter c)
        {
            buffedCharacter = c;
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
            Debug.Log("Battle Ready Rounds Remaining: " + roundsRemaining);
        }
        public override void OnRemove()
        {
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            buffedCharacter.RemoveBuff(this);
        }
        public override void OnTrigger()
        {

        }
        private void DurationTickDown()
        {
            roundsRemaining--;
            if (roundsRemaining <= 0)
            {
                OnRemove();
            }
        }
    }
}
