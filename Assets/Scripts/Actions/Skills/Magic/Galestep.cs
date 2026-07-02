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
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new Galestep(Weapon, SkillToken, this);
    }

    private class Galestep : WeaponAction
    {
        private GalestepSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 2;
        public override int STMCost => 25;
        public override bool IsAttack => false;
        public override int TargetRange => 0;
        public override Actor ActionUser { get; }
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
                _bits = new List<IActionBit>();
                return _bits;
            }
        }
        internal Galestep(IWeapon wObj, GameObject t, GalestepSkill skObj)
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
                ActionUser.ConsumeSTM(STMCost);
                ActionUser.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, Weapon));
                //NEED VFX
                yield return new WaitForSeconds(0.25f);
                ActionUser.ReceiveBuff(new GalestepBuff(2, 2));
                yield return new WaitForSeconds(1f);
            }
        }
        public override SimpleAction Copy()
        {
            Galestep ret = new Galestep(Weapon, Token, skillObj);
            return ret;
        }
        public override bool isInputComplete => true;
        public override IInputHandler GetInputHandler()
        {
            return new ConfirmInput(this);
        }
        public void HandleInput(PlayerController pc)
        {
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
        private Actor buffedCharacter;
        public GalestepBuff(int moveSpeed, int dur)
        {
            Name = "Galestep";
            MoveSpeedInt = moveSpeed;
            duration = dur;
            roundsRemaining = duration;
        }
        public override void OnApply(Actor c)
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


