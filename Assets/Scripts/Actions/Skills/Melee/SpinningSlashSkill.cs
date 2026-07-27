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
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        if (!subscribed)
        {
            Weapon.Owner.OnRoundEnd += (d) => ResetStacks(Weapon);
            subscribed = true;
        }
        return new SpinningSlash(Weapon, this);
    }

    public void ResetStacks(IWeapon Weapon)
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
    private class SpinningSlash : WeaponAction, SingleTarget
    {
        private SpinningSlashSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 1;
        public override int STMCost => 10;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        private float damage => Weapon.ATK * 0.5f;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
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
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = damage,
                Range = TargetRange,
                Target = Target
            };
            _bits.Add(hb);
        }
        internal SpinningSlash(IWeapon wObj, SpinningSlashSkill skObj)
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
                ActionUser.FaceTransform(Target.ObjectTransform);
                ActionUser.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, Weapon));
                skillObj.isUsedThisRound = true;
                skillObj.stacks++;

                Debug.Log("Spinning Slash: " + skillObj.stacks + "Stacks");
                yield return new WaitForSeconds(0.2f);

                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = ActionUser.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                yield return new WaitForSeconds(0.25f);
                string info = "";
                IActionBit bit = Bits.ElementAt(0);

                ((SingleTargetHit)bit).DamageBonus = 0.25f * skillObj.stacks;
                bit.Resolve(out info);
                if (info == "hit")
                {
                    Weapon.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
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
            SpinningSlash ret = new SpinningSlash(Weapon, skillObj);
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


