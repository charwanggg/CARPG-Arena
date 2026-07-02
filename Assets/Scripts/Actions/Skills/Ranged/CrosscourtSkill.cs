using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class CrosscourtSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Crosscourt";
    void Awake()
    {

    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new Crosscourt(Weapon, SkillToken, this);
    }

    private class Crosscourt : WeaponAction, SingleTarget
    {
        private CrosscourtSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 2;
        public override int STMCost => 25;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        private float damage => Weapon.ATK * 1.3f;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
        public override List<IActionBit> Bits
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
            IHitBit hb = new SingleTargetHit()
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = damage,
                Range = TargetRange,
                Target = Target,
                IsDeft = true
            };
            _bits.Add(hb);
        }
        internal Crosscourt(IWeapon wObj, GameObject t, CrosscourtSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.ConsumeSTM(STMCost);
                ActionUser.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, Weapon));

                yield return new WaitForSeconds(0.25f);

                string info = "";
                IActionBit bit = Bits.ElementAt(0);
                bit.Resolve(out info);
                if (info == "hit")
                {
                    Weapon.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                }

                yield return new WaitForSeconds(1f);
            }
        }
        private bool IsValidTarget(ITargetable target)
        {
            if (target == null)
            {
                return false;
            }

            Vector2Int actorPosition = ActionUser.ghost.BoardPosition;
            Vector2Int targetPosition = target.BoardPosition;
            Vector2Int delta = targetPosition - actorPosition;

            bool isStraightLine = delta.x == 0 || delta.y == 0 || delta.x + delta.y == 0;

            return !isStraightLine
                && BattleField.Distance(actorPosition, targetPosition) > 3
                && BattleField.InRange(TargetRange, actorPosition, targetPosition);
        }
        
        public void TargetTargetable(ITargetable target)
        {
            if (IsValidTarget(target))
            {
                Target = target;
                CreateBits();
            }
            else
            {
                Debug.Log("Invalid Crosscourt target");
                Target = null;
                _bits = null;
            }
        }

        public override SimpleAction Copy()
        {
            Crosscourt ret = new Crosscourt(Weapon, Token, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public override bool isInputComplete => (Target != null);
        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
}
}


