using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;
//MAYBE DO WEAPONObj.AD + 6
//ADDBUFFS TO ENEMY PLAYERS WHERE ONHIT THEY TAKE 6 more damage from the current player.
public class AngerIssuesSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VFXWrapper BuffVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Anger Issues";
    void Awake()
    {

    }
    public Action GetSkillAction(IWeapon weaponObj)
    {
        return new AngerIssues(weaponObj, this);
    }

    private class AngerIssues : Action
    {
        private AngerIssuesSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 1;
        public int STMCost => 25;
        public int TargetRange => 0;
        public bool IsAttack => false;
        public string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Rage and bolster yourself: for 2 rounds your attacks deal +6 flat damage on hit.");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public IActor Actor { get; private set; }
        private List<IActionBit> _bits;
        public List<IActionBit> Bits
        {
            get
            {
                _bits = new List<IActionBit>();
                return _bits;
            }
        }
        internal AngerIssues(IWeapon wObj, AngerIssuesSkill skObj)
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
                yield return new WaitForSeconds(1f);

                skillObj.BuffVFX.Play();
                skillObj.BuffVFX.transform.position = Actor.ObjectTransform.position;

                Actor.ReceiveBuff(new AngerIssuesBuff(7, 2));
                yield return new WaitForSeconds(1f);
            }
        }
        public Action Copy()
        {
            AngerIssues ret = new AngerIssues(weaponObj, skillObj);
            return ret;
        }
        public bool isInputComplete => true;
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
        public IInputHandler GetInputHandler()
        {
            return new ConfirmInput(this);
        }
    }
    private class AngerIssuesBuff : Buff
    {
        public int FlatDamageBonus { get; private set; }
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
        private int roundsRemaining;
        private int duration;
        private IActor buffedCharacter;
        private System.Action<ITargetable> OnHitEffect;
        public AngerIssuesBuff(int flatDamageBonus, int dur)
        {
            FlatDamageBonus = flatDamageBonus;
            duration = dur;
            roundsRemaining = dur;
        }
        public override void OnApply(IActor c)
        {
            buffedCharacter = c;
            OnHitEffect = (t) =>
            {
                if (t is IActor h)
                {
                    h.TakeDamageMitigated(FlatDamageBonus);
                }
            };
            c.OnHit += OnHitEffect;
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
        }
        public override void OnRemove()
        {
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            if (buffedCharacter != null)
            {
                buffedCharacter.OnHit -= OnHitEffect;
                buffedCharacter.RemoveBuff(this);
            }
            Debug.Log("Anger Issues removed.");
        }

        public override void OnTrigger()
        {
           
        }
        private void DurationTickDown()
        {
            roundsRemaining--;
            Debug.Log("Battle Ready Round Ticks Down");
            if (roundsRemaining <= 0)
            {
                buffedCharacter.RemoveBuff(this);
            }
        }

        public void OnTurnStart()
        {

        }
    }
}
