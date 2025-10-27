using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class BluntEndStrikeSkill : MonoBehaviour, IReactionSkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Blunt End Strike";
    public float stacks { get; private set; }
    void Awake()
    {
        HitVFX.enabled = false;
        SlashVFX.enabled = false;
    }
    public IReaction GetSkillReaction(IWeapon weaponObj)
    {
        return new BluntEndStrike(weaponObj, SkillToken, this);
    }

    private class BluntEndStrike : IReaction
    {
        public string Name => "Blunt End Strike";
        private BluntEndStrikeSkill skillObj;
        public string name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 0;
        public int STMCost => 20;
        public float DMGmult => 0;
        public string ResolutionInfo => "Parried";
        public bool IsAttack => false;
        public string description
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
        private ICharacter actor;
        private List<IActionBit> _bits;
        private ICharacter enemyTarget;
        public void ActivateReaction(HitBit currHB, List<IAction> actions, List<HitBit> bits)
        {
            // base.ActivateReaction(currHB, actions, bits);
            // ICharacter enemyTarget = currHB.Actor; 
            // ca = new CounterAttack(base.reactor, enemyTarget, base.weapon, base.reactor.Hands.ElementAt(1));
        }

        public IEnumerator ReactionResolveCoroutine 
        {
            get
            {
                // base.reactor.ChangeActionCount(1);
                // if (base.reactor is Hero)
                // {
                //     DuelManager.Instance.InsertActionFront(ca);
                // }
                yield return null;
            }
        }
        internal BluntEndStrike(IWeapon wObj, GameObject t, BluntEndStrikeSkill skObj)
        {
            actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }
    }
}
