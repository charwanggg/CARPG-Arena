using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class SparklingFireworkSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Sparking Firework";
    void Awake()
    {

    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new SparklingFirework(weaponObj, SkillToken, this);
    }

    private class SparklingFirework : IAction, SingleTarget
    {
        private SparklingFireworkSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int STMCost => 15;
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
        private float damage => weaponObj.ATK;
        private ICharacter actor;
        private List<IActionBit> _bits;
        private ICharacter enemyTarget;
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
                Damage = damage,
                Range = WeaponData.range,
                Target = enemyTarget
            };
            _bits.Add(hb);
        }
        internal SparklingFirework(IWeapon wObj, GameObject t, SparklingFireworkSkill skObj)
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
                    skillObj.HitVFX.enabled = true;
                    skillObj.HitVFX.Play();
                    skillObj.HitVFX.transform.position = ((HitBit)bit).Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                    enemyTarget.ReceiveBuff(new Airborne());
                    if (enemyTarget is Hero heroTarget)
                    {
                        heroTarget.Stun(1); 
                    }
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
            SparklingFirework ret = new SparklingFirework(weaponObj, Token, skillObj);
            ret.TargetCharacter(enemyTarget);
            return ret;
        }
        public bool isInputComplete => (enemyTarget != null);
        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTarget(this);
        }
    }
    private class Airborne : IBuff, ITriggeredEvent
    {
        public GameObject Icon { get; }
        public bool IsBuff => true;
        public BuffType buffType => BuffType.Other;
        private ICharacter airborneCharacter;
        private int roundsRemaining = 1;

        public void OnApply(ICharacter c)
        {
            airborneCharacter = c;
            c.OnTurnStart += OnTurnStart;
            DuelManager.Instance.OnRoundEnd += DurationTickDown;
            RemoveAllReactions(c); 
            Debug.Log("Airborne applied: Cannot react.");
        }

        public void Remove()
        {
            DuelManager.Instance.OnRoundEnd -= DurationTickDown;
            airborneCharacter.OnTurnStart -= OnTurnStart;
            Debug.Log("Airborne removed.");
        }

        private void OnTurnStart()
        {
            Remove(); 
        }

        private void DurationTickDown()
        {
            roundsRemaining--;
            if (roundsRemaining <= 0)
            {
                Remove();
            }
        }

        public IEnumerator EventCoroutine
        {
            get
            {
                yield return new WaitForSeconds(0.5f);
                Debug.Log("EVENT: Airborne");
                yield return new WaitForSeconds(0.5f);
            }
        }

        private void RemoveAllReactions(ICharacter c)
        {
            c.RemoveAllDeclaredReactions();
        }

        public float Modifier => throw new System.NotImplementedException();

        public void OnTrigger()
        {
            throw new System.NotImplementedException();
        }
    }
}