using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class NaturesLightSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect HealVFX;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    public string SkillName => skillData.DisplayName;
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
        return new NaturesLight(Weapon, this);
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
    private class NaturesLight : SkillAction, SingleTarget
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private NaturesLightSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 3, stm: 25);
        public override bool IsAttack => false;
        public override int TargetRange => Weapon.Range;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        public TargetType TargetType => global::TargetType.AllyAndSelf;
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
        }
        internal NaturesLight(IWeapon wObj, NaturesLightSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
            SourceSkill = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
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
            NaturesLight ret = new NaturesLight(Weapon, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public override bool isInputComplete => (Target != null);

        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
}
}


