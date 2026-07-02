using System.Collections;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class KineticBurstSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect VFX;
    [SerializeField] public GameObject SkillToken;
    [SerializeField] public GameObject KineticBurstPrefab;
    public string SkillName => "KineticBurst";
    void Awake()
    {
        
    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new KineticBurstAction(Weapon, this);
    }

    private class KineticBurstAction : WeaponAction, SpaceTarget, RectangleAOE
    {
        private KineticBurstSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => Weapon.xA;
        public override int STMCost => 25;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        private float damage => Weapon.AD * 1.25f;
        public Vector2Int Size => new Vector2Int(1, 5);
        public override Actor ActionUser { get; }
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
            AOEHit hb = new AOEHit()
            {
                ActionUser = this.ActionUser,
                Weapon = Weapon,
                Damage = damage,
            };
            _bits.Add(hb);
            Vector2Int start = new Vector2Int(TargetedSpace.x, TargetedSpace.y - 2);
            for (int i = 0; i < Size.y; i++)
            {
                Vector2Int pos = new Vector2Int(start.x, start.y + i);
                if (!BattleField.Instance.WithinBounds(pos)) continue;
                hb.AddSpace(pos);
            }
        }

        internal KineticBurstAction(IWeapon wObj, KineticBurstSkill skObj)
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
                yield return new WaitForSeconds(0.7f);
                string info;
                Bits.ElementAt(0).Resolve(out info);
            }
        }

        public override SimpleAction Copy()
        {
            KineticBurstAction ret = new KineticBurstAction(Weapon, skillObj);
            ret.TargetSpace(TargetedSpace);
            return ret;
        }

        private Vector2Int TargetedSpace;
        public void TargetSpace(Vector2Int coords)
        {
            if (BattleField.InRange(TargetRange, ActionUser.ghost.BoardPosition, coords)
                && BattleField.Instance.WithinBounds(coords))
            {
                TargetedSpace = coords;
                CreateBits();
            }
        }
        public override bool isInputComplete => true;
        public override IInputHandler GetInputHandler()
        {
            return null;
        }
} 
}


