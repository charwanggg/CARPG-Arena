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
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public BuffVFX galeStepBuffVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Galestep";
    void Awake()
    {

    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new Galestep(Weapon, this);
    }

    private class Galestep : SkillAction, InstantResolution
    {
        public override IChoiceCodec ChoiceCodec => NoChoiceCodec.Instance;
        private GalestepSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 2, stm: 25);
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
        internal Galestep(IWeapon wObj, GalestepSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
            SourceSkill = skObj;
        }
        private Buff InstantResolveBuff;
        public void InstantResolve()
        {
            Debug.Log("Instant Resolve");
            GalestepBuff buff = new GalestepBuff(2, 2);
            InstantResolveBuff = buff;
            ActionUser.ghost.ReceiveBuff(buff);
        }

        public void Undo()
        {
            ActionUser.ghost.RemoveBuff(InstantResolveBuff);
            InstantResolveBuff = null;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                yield return new WaitForSeconds(0.6f);
                BuffVFX buffVFX = Instantiate(skillObj.galeStepBuffVFX);
                buffVFX.transform.position = ActionUser.CharAnimator.Animator.transform.position;
                buffVFX.transform.rotation = ActionUser.CharAnimator.Animator.transform.rotation;
                buffVFX.transform.SetParent(ActionUser.CharAnimator.Animator.transform);

                GalestepBuff buff = new GalestepBuff(2, 2);
                buffVFX.SubscribeToBuff(buff);

                ActionUser.ReceiveBuff(buff);

                yield return new WaitForSeconds(0.3f);
            }
        }
        public override SimpleAction Copy()
        {
            Galestep ret = new Galestep(Weapon, skillObj);
            return ret;
        }
        public override bool isInputComplete => true;
        public override IInputHandler GetInputHandler()
        {
            return new ConfirmInput(this);
        }
}
    
    private class GalestepBuff : Buff
    {
        public override bool IsUnique => true;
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
                BuffType.MoveSpeedInt => MoveSpeedInt,
                _ => 0f,
            };
        }

        public override bool IsBuff => true;
        public GalestepBuff(int moveSpeed, int dur)
        {
            Name = "Galestep";
            MoveSpeedInt = moveSpeed;
            Duration = BattleDuration.Rounds(dur);
        }
        public override void OnApply(Actor c)
        {
            AfflictedCharacter = c;
        }

        public Buff Copy()
        {
            return new GalestepBuff((int) MoveSpeedInt, Duration.Remaining);
        }
    }
}


