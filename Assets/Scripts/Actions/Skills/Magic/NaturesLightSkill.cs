using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class NaturesLightSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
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
        return new NaturesLight(Weapon, SkillToken, this);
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
    private class NaturesLight : WeaponAction, SingleTarget
    {
        private NaturesLightSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 3, stm: 25);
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
        internal NaturesLight(IWeapon wObj, GameObject t, NaturesLightSkill skObj)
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
                ActionUser.ConsumeSTM(Cost.Stamina);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
               
                yield return new WaitForSeconds(0.75f);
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
                        DuelManager.Instance.ReportDamageFeedback(
                            c,
                            "+" + ((int) heal).ToString(),
                            DamageFeedbackType.Healing);
                    }
                }
                skillObj.isUsedThisRound = true;

                yield return new WaitForSeconds(0.4f);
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
            NaturesLight ret = new NaturesLight(Weapon, Token, skillObj);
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


