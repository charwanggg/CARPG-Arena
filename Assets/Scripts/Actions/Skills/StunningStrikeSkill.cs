using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class StunningStrikeSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Stunning Strike";
    void Awake()
    {
        HitVFX.enabled = false;
        SlashVFX.enabled = false;
    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new StunningStrike(weaponObj, SkillToken, this);
    }

    private class StunningStrike : IAction
    {
        private StunningStrikeSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int STMCost => 20;
        public bool IsAttack => false;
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
        private ICharacter actor;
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
                Actor = actor,
                Damage = 0,
                Range = WeaponData.range,
                Target = actor
            };
            _bits.Add(hb);
        }
        internal StunningStrike(IWeapon wObj, GameObject t, StunningStrikeSkill skObj)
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
                IActionBit bit = Bits.ElementAt(0);
                bit.Resolve(out info);
                if (info == "hit")
                {
                    StunningStrikeBuff b = new StunningStrikeBuff(3);
                    b.OnApply(actor);
                    actor.HandleOnHit();
                }
                //end player turn
                yield return new WaitForSeconds(1f);
                skillObj.SlashVFX.Stop();
                skillObj.HitVFX.Stop();
            }
        }

        public IAction Copy()
        {
            StunningStrike ret = new StunningStrike(weaponObj, Token, skillObj);
            return ret;
        }
        public bool isInputComplete => true;
        public void HandleInput(PlayerController pc)
        {
        }
    }

    private class StunningStrikeBuff : IBuff
    {
        public GameObject Icon { get; }
        public BuffType buffType => BuffType.Other;
        public bool IsBuff => true;
        public float Modifier => 0f;
        private int stunAmount;
        private ICharacter buffedCharacter;

        public StunningStrikeBuff(int stunA)
        {
            stunAmount = stunA;
        }

        public void OnApply(ICharacter c)
        {
            buffedCharacter = c;
            c.ReceiveBuff(this);
            if (c is Hero h)
            {
                h.GrantNextAttackStun(stunAmount);
            }
            c.OnHit += OnTrigger;
        }

        public void OnTrigger()
        {
            Remove();
        }

        public void Remove()
        {
            if (buffedCharacter != null)
            {
                buffedCharacter.OnHit -= OnTrigger;
                buffedCharacter.RemoveBuff(this);
            }
        }
    }
}
