using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class SpinningSlashSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Spinning Slash";
    public bool isUsedThisRound;
    private bool isUsedLastRound;
    private bool subscribed;
    public float stacks { get; private set; }
    void Awake()
    {
        subscribed = false;
    }
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        if (!subscribed)
        {
            weaponObj.Owner.OnRoundEnd += (d) => ResetStacks(weaponObj);
            subscribed = true;
        }
        return new SpinningSlash(weaponObj, this);
    }

    public void ResetStacks(IWeapon weaponObj)
    {
        Debug.Log("Try Resetting Stacks");
        if (!isUsedThisRound && !isUsedLastRound)
        {
            stacks = 0;
        }
        isUsedLastRound = false;

        if (isUsedThisRound)
        {
            isUsedLastRound = true;
        }
        isUsedThisRound = false;
    }
    private class SpinningSlash : SimpleAction, SingleTarget
    {
        private SpinningSlashSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int TargetRange => weaponObj.Range;
        public override int ActionCost => 1;
        public override int STMCost => 10;
        public override bool IsAttack => true;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        private float damage => weaponObj.ATK * 0.5f;
        public override IActor Actor { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        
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
                Actor = Actor,
                Damage = damage,
                Range = TargetRange,
                Target = Target
            };
            _bits.Add(hb);
        }
        internal SpinningSlash(IWeapon wObj, SpinningSlashSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));
                skillObj.isUsedThisRound = true;
                skillObj.stacks++;

                Debug.Log("Spinning Slash: " + skillObj.stacks + "Stacks");
                yield return new WaitForSeconds(0.7f);

                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                yield return new WaitForSeconds(0.25f);
                string info = "";
                IActionBit bit = Bits.ElementAt(0);

                ((SingleTargetHit)bit).DamageBonus = 0.25f * skillObj.stacks;
                bit.Resolve(out info);
                if (info == "hit")
                {
                    weaponObj.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                }
                //yield return new WaitForSeconds(0.25f);
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        
        public override SimpleAction Copy()
        {
            SpinningSlash ret = new SpinningSlash(weaponObj, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public override bool isInputComplete => (Target != null);
        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
        public override void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }
}

