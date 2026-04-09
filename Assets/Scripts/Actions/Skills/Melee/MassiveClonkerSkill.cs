using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class MassiveClonkerSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Massive Clonker";

    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new MassiveClonker(weaponObj, SkillToken, this);
    }

    private class MassiveClonker : IAction, SingleTarget
    {
        private MassiveClonkerSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 2;
        public int STMCost => 25;
        private float damage => weaponObj.ATK;
        public int TargetRange => 1;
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
        public ICharacter Actor { get; private set; }
        public ITargetable Target { get; private set; }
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
            SingleTargetHit hb = new SingleTargetHit()
            {
                Actor = Actor,
                Damage = damage,
                Range = new Vector2Int(TargetRange, TargetRange),
                Target = Target
            };
            _bits.Add(hb);
        }
        internal MassiveClonker(IWeapon wObj, GameObject t, MassiveClonkerSkill skObj)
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
                yield return new WaitForSeconds(0.8f);

                //skillObj.SlashVFX.Play();
                //skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                string info = "";
                IActionBit bit = Bits.ElementAt(0);
                ((SingleTargetHit)bit).Damage = damage;
                bit.Resolve(out info);

                if (info == "hit")
                {
                    weaponObj.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                    if (Target is Hero targetHero)
                    {
                        targetHero.Stun(3);
                    }
                }
            }
        }
        public void TargetTargetable(ITargetable target)
        {
            if (target is ICharacter targetCharacter && targetCharacter.TeamID != Actor.TeamID
                && BattleField.InStepRange(1, Actor.ghost.BoardPosition, target.BoardPosition))
            {
                Target = target;
                CreateBits();
            }
        }

        public IAction Copy()
        {
            MassiveClonker ret = new MassiveClonker(weaponObj, Token, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public bool isInputComplete => (Target != null);
        public IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTarget(this);
        }
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }
}
