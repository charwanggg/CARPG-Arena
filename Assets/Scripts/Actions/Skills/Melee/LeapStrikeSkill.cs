using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class LeapStrikeSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationData animData;
    [SerializeField] public GameObject SkillToken;

    public string SkillName => "New Skill Name";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new NewSkillName(weapon, this);
    }

    private class NewSkillName : WeaponAction, Movement, SingleTarget, SpaceTarget
    {
        private LeapStrikeSkill skillObj;

        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 1;
        public override int STMCost => 10;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public override Actor Actor { get; }
        public ITargetable Target { get; private set; }

        //Movement
        public int spacesLeft {get; private set; }
        public Vector2Int Starting {get; private set; }
        public Vector2Int Destination {get; private set; }
        public List<Vector2Int> path
        {
            get
            {
                List<Vector2Int> ret = new List<Vector2Int>
                {
                    Starting,
                    Destination
                };
                return ret;
            }
        }

        private List<IActionBit> _bits;

        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Describe what the skill does.");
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

                IHitBit hb = new SingleTargetHit()
                {
                    Actor = Actor,
                    Damage = 0.75f * Weapon.ATK,
                    Weapon = Weapon,
                    Range = 1,
                    Target = this.Target,
                };

                return _bits;
            }
        }

        private void CreateBits()
        {
            _bits = new List<IActionBit>();
            // Add hit, move, heal, status, or other action bits here.
        }

        internal NewSkillName(IWeapon weapon, LeapStrikeSkill skill)
        {
            Actor = weapon.Owner;
            Weapon = weapon;
            Owner = weapon.Owner;
            skillObj = skill;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, Weapon));

                yield return new WaitForSeconds(0.25f);

                string info = "";
                foreach (IActionBit bit in Bits)
                {
                    bit.Resolve(out info);
                }
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public void TargetSpace(Vector2Int boardSpace)
        {
            if (BattleField.InRange(spacesLeft, Actor.ghost.BoardPosition, boardSpace))
            {
                if (BattleField.Instance.WithinBounds(boardSpace))
                {
                    Destination = boardSpace;
                }
            }
            else
            {
                Debug.Log("out of range");
            }
        }

        public override SimpleAction Copy()
        {
            NewSkillName copy = new NewSkillName(Weapon, skillObj);
            copy.TargetTargetable(Target);
            return copy;
        }

        public override bool isInputComplete => Target != null;

        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
    }
}
