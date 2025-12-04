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
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Anger Issues";
    void Awake()
    {

    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new AngerIssues(weaponObj, SkillToken, this);
    }

    private class AngerIssues : IAction
    {
        private AngerIssuesSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int STMCost => 25;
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
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        public int ActionCost => 1;
        public ICharacter Actor { get; private set; }
        private ICharacter buffTarget => Actor; //Can i just do this here??????? Do i need to initialize this properly?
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
                Damage = 0,
                Range = WeaponData.range,
                Target = buffTarget //maybe taget actor?
            };
            _bits.Add(hb);
        }
        internal AngerIssues(IWeapon wObj, GameObject t, AngerIssuesSkill skObj)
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

                yield return new WaitForSeconds(0.25f);

                string info = "";
                IActionBit bit = Bits.ElementAt(0);
                bit.Resolve(out info);
                if (info == "hit")
                {
                    AngerIssuesBuff b = new AngerIssuesBuff(6f, 2);
                    b.OnApply(buffTarget);
                    Actor.HandleOnHit();
                }

                yield return new WaitForSeconds(1f);
            }
        }
        /*
        public void TargetCharacter(ICharacter character)
        {
            buffTarget = character;
            CreateBits();
        }
        */
        public IAction Copy()
        {
            AngerIssues ret = new AngerIssues(weaponObj, Token, skillObj);
            return ret;
        }
        public bool isInputComplete => (buffTarget != null);
        public void HandleInput(PlayerController pc)
        {
            //pc.HandleSingleTarget(this); Do we need this because it is self buff?
        }
    }
    private class AngerIssuesBuff : IBuff, ITriggeredEvent
    {

        public float FlatDamageBonus { get; private set; }
        public GameObject Icon { get; }
        public BuffType buffType => BuffType.Other;
        public bool IsBuff => true;
        private int roundsRemaining;
        private int duration = 2; //Rounds
        private ICharacter buffedCharacter;
        public AngerIssuesBuff(float flatDamageBonus, int dur)
        {
            FlatDamageBonus = flatDamageBonus;
            duration = dur;
            roundsRemaining = dur;
        }
        public void OnApply(ICharacter c)
        {
            buffedCharacter = c;
            c.ReceiveBuff(this);
            //c.OnTurnStart += OnTrigger;
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
            Debug.Log("Battle Ready Rounds Remaining: " + roundsRemaining);
        }
        public void Remove()
        {
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            if (buffedCharacter != null)
            {
                buffedCharacter.OnTurnStart -= OnTrigger;
                buffedCharacter.RemoveBuff(this);
            }
            Debug.Log("Anger Issues removed.");
        }

        public void OnTrigger()
        {
            //DuelManager.Instance.QueueTurnEvent(EventCoroutine);
        }
        private void DurationTickDown()
        {
            roundsRemaining--;
            Debug.Log("Battle Ready Round Ticks Down");
            if (roundsRemaining <= 0)
            {
                Remove();
                Debug.Log("Battle Ready Removed");
            }
        }

        public void OnTurnStart()
        {

        }

        public IEnumerator EventCoroutine
        {
            get
            {
                yield return new WaitForSeconds(0.5f);
                Debug.Log("EVENT: Anger Issues Ready");
                //apply buffs to buffedCharacter.
                yield return new WaitForSeconds(0.5f);
            }
        }

        //public float Modifier => throw new System.NotImplementedException();
        //Im a bit confused what this does?
        public float Modifier => FlatDamageBonus;
    }
}
