using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;
//MAYBE DO Weapon.AD + 6
//ADDBUFFS TO ENEMY PLAYERS WHERE ONHIT THEY TAKE 6 more damage from the current player.
public class AngerIssuesSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VFXWrapper GetBuffVFX;
    [SerializeField] public BuffVFX persistentVFX;
    [SerializeField] public GameObject OnHitVFX;

    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Anger Issues";
    void Awake()
    {

    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new AngerIssues(Weapon, this);
    }

    private class AngerIssues : SkillAction
    {
        public override IChoiceCodec ChoiceCodec => NoChoiceCodec.Instance;
        private AngerIssuesSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 25);
        public override bool IsAttack => false;
        public override int TargetRange => 0;
        public override Actor ActionUser { get; }
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Rage and bolster yourself: for 2 rounds your attacks deal +6 flat damage on hit.");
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
        internal AngerIssues(IWeapon wObj, AngerIssuesSkill skObj)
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
                yield return new WaitForSeconds(1f);

                skillObj.GetBuffVFX.Play();
                skillObj.GetBuffVFX.transform.position = ActionUser.ObjectTransform.position;

                ActionUser.ReceiveBuff(new AngerIssuesBuff(7, 2, skillObj));
                yield return new WaitForSeconds(1f);
            }
        }
        public override SimpleAction Copy()
        {
            AngerIssues ret = new AngerIssues(Weapon, skillObj);
            return ret;
        }
        public override bool isInputComplete => true;
public override IInputHandler GetInputHandler()
        {
            return new ConfirmInput(this);
        }
    }
    private class AngerIssuesBuff : Buff
    {
        public override bool IsUnique => true;
        public int FlatDamage { get; private set; }
        public GameObject Icon { get; }
        public override bool isType(BuffType t)
        {
            return false;
        }
        public override float getModifierOfType(BuffType t)
        {
            return 0f;
        }
        public override bool IsBuff => true;
        private Actor buffedCharacter;
        private AngerIssuesSkill skillObj;
        private System.Action<IHitBit, ITargetable> OnHitEffect;
        public AngerIssuesBuff(int flatDamageBonus, int dur, AngerIssuesSkill skill)
        {
            Name = "Anger Issues";
            FlatDamage = flatDamageBonus;
            Duration = BattleDuration.Rounds(dur);
            skillObj = skill;

        }
        public override void OnApply(Actor c)
        {
            BuffVFX instance = Instantiate(skillObj.persistentVFX, c.CharAnimator.Animator.transform);
            instance.transform.localPosition = Vector3.zero;
            instance.SubscribeToBuff(this);
            
            buffedCharacter = c;

            OnHitEffect = (hit, t) =>
            {
                if (t is Actor h)
                {
                    DuelManager.Instance.DispatchCoroutine(OnHitCoroutine(h));
                }
            };
            c.OnHit += OnHitEffect;
        }
        private IEnumerator OnHitCoroutine(Actor target)
        {
            DuelManager.Instance.AddFillerTime(0.2f);
            yield return new WaitForSeconds(0.2f);
            GameObject g = Instantiate(skillObj.OnHitVFX);
            g.transform.position = target.GetModelCenter();
            yield return new WaitForSeconds(0.2f);
            target.TakeDamageMitigated(FlatDamage);
        }
        public override void OnRemove()
        {
            buffedCharacter.OnHit -= OnHitEffect;
            Debug.Log("Anger Issues removed.");
        }

        public void OnTurnStart()
        {

        }
    }
}


