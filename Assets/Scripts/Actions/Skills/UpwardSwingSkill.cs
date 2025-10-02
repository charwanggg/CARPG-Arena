using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class UpwardSwingSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string Name => "Upward Swing";
    void Awake()
    {

    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new UpwardSwing(weaponObj, SkillToken, this);
    }

    private class UpwardSwing : IAction, SingleTarget
    {
        private UpwardSwingSkill skillObj;
        public string name => skillObj.Name;
        public GameObject Token => skillObj.SkillToken;
        public int STMCost => 25;
        public bool IsAttack => true;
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
        public int ActionCost => 1;
        private float damage => weaponObj.ATK * 0.7f;
        private ICharacter actor;
        private List<IActionBit> _bits;
        private ICharacter enemyTarget;
        public List<IActionBit> bits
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
                Actor = actor,
                Damage = damage,
                Range = WeaponData.range,
                Target = enemyTarget
            };
            _bits.Add(hb);
        }
        internal UpwardSwing(IWeapon wObj, GameObject t, UpwardSwingSkill skObj)
        {
            actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }

        public IEnumerator ResolveCoroutine
        {
            get
            {
                actor.ConsumeSTM(STMCost);
                actor.Animator.PlayAnim(skillObj.animClip);

                skillObj.SlashVFX.enabled = true;
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                yield return new WaitForSeconds(0.25f);

                string info = "";
                IActionBit bit = bits.ElementAt(0);
                bit.Resolve(out info);
                if (info == "hit")
                {
                    skillObj.HitVFX.enabled = true;
                    skillObj.HitVFX.Play();
                    skillObj.HitVFX.transform.position = ((HitBit)bit).Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                    //sAirborne a = new Airborne();
                    //a.Apply(enemyTarget);
                    actor.HandleOnHit();
                }

                yield return new WaitForSeconds(1f);
                skillObj.SlashVFX.Stop();
                skillObj.HitVFX.Stop();
            }
        }

        public void TargetCharacter(ICharacter character)
        {
            enemyTarget = character;
            CreateBits();
        }

        public IAction Copy()
        {
            UpwardSwing ret = new UpwardSwing(weaponObj, Token, skillObj);
            ret.TargetCharacter(enemyTarget);
            return ret;
        }
        public bool isInputComplete => (enemyTarget != null);
        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTarget(this);
        }
    }
    // private class Airborne : IBuff, ITriggeredEvent
    // {
    //     public GameObject Icon { get; }
    //     public bool IsBuff => false;
    //     private int roundsRemaining;
    //     private int duration = 1;
    //     private ICharacter airborneCharacter;
    //     public Airborne()
    //     {
    //     }
    //     public void Apply(ICharacter c)
    //     {
    //         airborneCharacter = c;
    //         c.OnTurnStart += Trigger;
    //         DuelManager.Instance.OnRoundEnd += DurationTickDown;
    //         Debug.Log("Airborne Rounds Remaining: " + roundsRemaining);
    //     }
    //     public void Remove()
    //     {
    //         DuelManager.Instance.OnRoundEnd -= DurationTickDown;
    //         airborneCharacter.OnTurnStart -= Trigger;
    //     }

    //     private void Trigger()
    //     {
    //         DuelManager.Instance.QueueTurnEvent(EventCoroutine);
    //     }
    //     private void DurationTickDown()
    //     {
    //         roundsRemaining--;
    //         Debug.Log("Airborne Round Ticks Down");
    //         if (roundsRemaining <= 0)
    //         {
    //             Remove();
    //             Debug.Log("Airborne Removed");
    //         }
    //     }

    //     public IEnumerator EventCoroutine
    //     {
    //         get
    //         {
    //             yield return new WaitForSeconds(0.5f);
    //             Debug.Log("EVENT: Airborne");
    //             // airborneCharacter.canReact = false; add airborne setter method to ICharacter
    //             yield return new WaitForSeconds(0.5f);
    //         }
    //     }

    // }
}