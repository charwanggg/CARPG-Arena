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
        HealVFX.enabled = false;
    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        if (!subscribed)
        {
            weaponObj.Owner.OnRoundEnd += (d) => ResetStacks(weaponObj);
            subscribed = true;
        }
        return new HealingLight(weaponObj, SkillToken, this);
    }

    public void ResetStacks(IWeapon weaponObj)
    {
        isUsedLastRound = false;

        if (isUsedThisRound)
        {
            isUsedLastRound = true;
        }
        isUsedThisRound = false;
    }
    private class HealingLight : IAction, SingleTarget
    {
        private HealingLightSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 3;
        public int STMCost => 25;
        public int TargetRange => weaponObj.Range;
        public bool IsAttack => false;
        public string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Target yourself or an ally. You heal them by 2x MAG. If you healed them already this round or the last, the healing is reduced by 25%.");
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
        }
        internal HealingLight(IWeapon wObj, GameObject t, HealingLightSkill skObj)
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
               
                yield return new WaitForSeconds(2.0f);
                skillObj.HealVFX.Play();
                skillObj.HealVFX.transform.position = Target.ObjectTransform.position + new Vector3(0, 0.6f, 0);

                if (BattleField.InRange(TargetRange, Actor.BoardPosition, Target.BoardPosition))
                {
                    float heal = ((Hero)Actor).MAG * 2;
                    if (skillObj.isUsedLastRound || skillObj.isUsedThisRound)
                    {
                        heal *= 0.75f;
                    }
                    if (Target is ICharacter c)
                    {
                        c.ReceiveHealing((int) heal);
                    }
                }
                skillObj.isUsedThisRound = true;
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            if (target is ICharacter c && c.TeamID == Actor.TeamID)
            {
                Target = target;
            }
            CreateBits();
        }
        
        public IAction Copy()
        {
            HealingLight ret = new HealingLight(weaponObj, Token, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public bool isInputComplete => (Target != null);

        public IInputHandler GetInputHandler()
        {
            SingleTargetInput sti = new SingleTargetInput(this);
            sti.SetTargetType(2);
            return sti;
        }

        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTargetAlly(this);
        }
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }
}
