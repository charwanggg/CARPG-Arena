using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class HealingLightSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect HealVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Nature's Light";
    public bool isUsedThisRound;
    private bool isUsedLastRound;
    private bool subscribed;
    public float stacks { get; private set; }
    void Awake()
    {
        subscribed = false;
    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        if (!subscribed)
        {
            Weapon.Owner.OnRoundEnd += (d) => ResetStacks(Weapon);
            subscribed = true;
        }
        return new HealingLight(Weapon, SkillToken, this);
    }

    public void ResetStacks(IWeapon Weapon)
    {
        isUsedLastRound = false;

        if (isUsedThisRound)
        {
            isUsedLastRound = true;
        }
        isUsedThisRound = false;
    }
    private class HealingLight : WeaponAction, SingleTarget
    {
        private HealingLightSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 3;
        public override int STMCost => 25;
        public override bool IsAttack => false;
        public override int TargetRange => Weapon.Range;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Target yourself or an ally. You heal them by 2x MAG. If you healed them already this round or the last, the healing is reduced by 25%.");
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
        }
        internal HealingLight(IWeapon wObj, GameObject t, HealingLightSkill skObj)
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
               
                yield return new WaitForSeconds(2.0f);
                skillObj.HealVFX.Play();
                skillObj.HealVFX.transform.position = Target.ObjectTransform.position + new Vector3(0, 0.3f, 0);

                if (BattleField.InRange(TargetRange, ActionUser.BoardPosition, Target.BoardPosition))
                {
                    float heal = ((Hero)ActionUser).MAG * 2;
                    if (skillObj.isUsedLastRound || skillObj.isUsedThisRound)
                    {
                        heal *= 0.75f;
                    }
                    if (Target is Actor c)
                    {
                        c.ReceiveHealing((int) heal);
                    }
                }
                skillObj.isUsedThisRound = true;
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            if (target is Actor c && c.TeamID == ActionUser.TeamID)
            {
                Target = target;
            }
            CreateBits();
        }
        
        public override SimpleAction Copy()
        {
            HealingLight ret = new HealingLight(Weapon, Token, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public override bool isInputComplete => (Target != null);

        public override IInputHandler GetInputHandler()
        {
            SingleTargetInput sti = new SingleTargetInput(this);
            sti.SetTargetType(2);
            return sti;
        }
}
}


