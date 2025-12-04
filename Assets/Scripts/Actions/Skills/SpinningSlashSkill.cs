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
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Spinning Slash";
    public bool isUsedThisRound;
    private bool isUsedLastRound;
    private bool subscribed;
    public float stacks { get; private set; }
    void Awake()
    {
        subscribed = false;
        HitVFX.enabled = false;
        SlashVFX.enabled = false;
    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        if (!subscribed)
        {
            weaponObj.Owner.OnRoundEnd += (d) => ResetStacks(weaponObj);
            subscribed = true;
        }
        return new SpinningSlash(weaponObj, SkillToken, this);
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
    private class SpinningSlash : IAction, SingleTarget
    {
        private SpinningSlashSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int STMCost => 10;
        public bool IsAttack => true;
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
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        public int ActionCost => 1;
        private float damage => weaponObj.ATK * 0.5f;
        public ICharacter Actor { get; private set; }
        public ICharacter Target { get; private set; }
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
            HitBit hb = new HitBit()
            {
                Actor = Actor,
                Damage = damage * (1f + 0.5f * skillObj.stacks),
                Range = WeaponData.range,
                Target = Target
            };
            _bits.Add(hb);
        }
        internal SpinningSlash(IWeapon wObj, GameObject t, SpinningSlashSkill skObj)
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
                Actor.CharAnimator.PlayAnim(skillObj.animClip);
                skillObj.isUsedThisRound = true;
                skillObj.stacks++;

                Debug.Log(skillObj.stacks + "Stacks");
                yield return new WaitForSeconds(1.0f);

                skillObj.SlashVFX.enabled = true;
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                yield return new WaitForSeconds(0.25f);
                string info = "";
                IActionBit bit = Bits.ElementAt(0);

                ((HitBit)bit).Damage = damage * (1f + 0.25f * skillObj.stacks);
                bit.Resolve(out info);
                if (info == "hit")
                {
                    skillObj.HitVFX.enabled = true;
                    skillObj.HitVFX.Play();
                    skillObj.HitVFX.transform.position = ((HitBit)bit).Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                }

                yield return new WaitForSeconds(1f);
                skillObj.SlashVFX.Stop();
                skillObj.HitVFX.Stop();
            }
        }

        public void TargetCharacter(ICharacter character)
        {
            Target = character;
            CreateBits();
        }
        
        public IAction Copy()
        {
            SpinningSlash ret = new SpinningSlash(weaponObj, Token, skillObj);
            ret.TargetCharacter(Target);
            return ret;
        }
        public bool isInputComplete => (Target != null);

        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTarget(this);
        }
    }
}
