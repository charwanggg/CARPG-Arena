using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.VFX;

public class WarCrySkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string Name => "WarCry";
    void Awake()
    {

    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new WarCry(weaponObj, SkillToken, this);
    }

    private class WarCry : IAction
    {
        private WarCrySkill skillObj;
        public string name => skillObj.Name;
        public GameObject Token => skillObj.SkillToken;
        public int STMCost => 25;
        public bool IsAttack => false;
        public string description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("You roar and bolster yourself.");
                desc.AppendLine("For the next 2 rounds, your first attack every turn costs 1 less Action.");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        public int ActionCost => 2;
        private ICharacter actor;
        private List<IActionBit> _bits;
        private ICharacter enemyTarget;
        public List<IActionBit> bits
        {
            get
            {
                return new List<IActionBit>();
            }
        }
        
        internal WarCry(IWeapon wObj, GameObject t, WarCrySkill skObj)
        {
            actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }

        public IEnumerator ResolveCoroutine
        {
            get
            {
                /*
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
                    Bleed b = new Bleed(0.05f, 2);
                    b.Apply(enemyTarget);
                    actor.HandleOnHit();
                }

                yield return new WaitForSeconds(1f);
                skillObj.SlashVFX.Stop();
                skillObj.HitVFX.Stop();
                */
                WarCryBuff buff = new WarCryBuff();
                buff.OnApply(actor);

                yield return new WaitForSeconds(1f);
            }
        }

        public IAction Copy()
        {
            return new WarCry(weaponObj, Token, skillObj);
        }
        public bool isInputComplete => true;
        public void HandleInput(PlayerController pc) { }
    }
    private class WarCryBuff : IBuff
    {
        public GameObject Icon { get; }
        public bool IsBuff => true;
        public BuffType buffType => BuffType.AttackActionReduction;
        public float Modifier
        {
            get
            {
                if (isActive)
                {
                    return 1f;
                }
                return 0f;
            }
        }
        private int duration = 2; //Rounds
        private int roundsRemaining;
        private ICharacter buffedCharacter;
        private bool isActive = false;
        private IAction buffedAction;
        private Action<IAction> buffHandler;
        private Action<IAction> buffResetHandler;
        public WarCryBuff()
        {
            roundsRemaining = duration;
        }
        public void OnApply(ICharacter c)
        {
            buffedCharacter = c;
            c.OnTurnStart += activateBuff;

            buffHandler = (a) => onBuffAction(a);
            buffResetHandler = (a) => onRemoveBuffedAction(a);

            ((Hero)c).OnAddAction += buffHandler;
            ((Hero)c).OnRemoveAction += buffResetHandler;

            DuelManager.Instance.OnRoundEnd += DurationTickDown;
            Debug.Log("Bleed Applied");
        }
        public void Remove()
        {
            buffedCharacter.RemoveBuff(this);
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            buffedCharacter.OnTurnStart -= activateBuff;

            ((Hero)buffedCharacter).OnAddAction -= buffHandler;
            ((Hero)buffedCharacter).OnRemoveAction -= buffResetHandler;
        }

        private void activateBuff()
        {
            isActive = true;
        }
        private void onBuffAction(IAction a)
        {
            isActive = false;
            buffedAction = a;
        }

        private void onRemoveBuffedAction(IAction a)
        {
            if (a == buffedAction)
            {
                isActive = true;
                buffedAction = null;
            }
        }

        public void OnTrigger()
        {
        }
        private void DurationTickDown()
        {
            roundsRemaining--;
            Debug.Log("War Cry ticks down");
            if (roundsRemaining <= 0)
            {
                Remove();
            }
        }

    }
}
