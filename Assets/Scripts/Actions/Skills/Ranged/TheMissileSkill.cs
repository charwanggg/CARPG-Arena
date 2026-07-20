using System.Collections;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class TheMissileSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect VFX;
    [SerializeField] public GameObject SkillToken;
    [SerializeField] public GameObject TheMissilePrefab;
    public string SkillName => "TheMissile";
    void Awake()
    {
        
    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new TheMissileAction(Weapon, this);
    }

    private class TheMissileAction : WeaponAction, SpaceTarget, RectangleAOE
    {
        private TheMissileSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 5;
        public override int STMCost => 20;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
         private float damage => Weapon.ATK * 0.9f;
        public Vector2Int Size => new Vector2Int(3, 3);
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
            //Center Damage
            _bits = new List<IActionBit>();
            AOEHit centerHit = new AOEHit()
            {
                ActionUser = this.ActionUser,
                Weapon = Weapon,
                Damage = damage,
            };
            centerHit.AddSpace(TargetedSpace); // Center 1x1 area
            _bits.Add(centerHit);

            //Rad 1 AOE damage
            AOEHit surroundingHit = new AOEHit()
            {
                ActionUser = this.ActionUser,
                Weapon = Weapon,
                Damage = damage,
            };
            _bits.Add(surroundingHit);

            List<Vector2Int> aoe = BattleField.Instance.GetAreaOfEffect(1);

            foreach (Vector2Int pos in aoe)
            {
                Vector2Int target = pos + TargetedSpace;
                if (!BattleField.Instance.WithinBounds(pos)) continue;
                surroundingHit.AddSpace(target);
            }

            //Rad 2 AOE damage
            AOEHit surroundingHit2 = new AOEHit()
            {
                ActionUser = this.ActionUser,
                Weapon = Weapon,
                Damage = damage,
            };
            _bits.Add(surroundingHit2);

            aoe = BattleField.Instance.GetAreaOfEffect(2);

            foreach (Vector2Int pos in aoe)
            {
                Vector2Int target = pos + TargetedSpace;
                if (!BattleField.Instance.WithinBounds(pos)) continue;
                surroundingHit2.AddSpace(target);
            }
        }

        internal TheMissileAction(IWeapon wObj, TheMissileSkill skObj)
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
                Bits[0].Resolve(out info);
                Bits[1].Resolve(out info);
                Bits[2].Resolve(out info);
            }
        }

        public override SimpleAction Copy()
        {
            TheMissileAction ret = new TheMissileAction(Weapon, skillObj);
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
            return new TheMissileInput(this);
        }
    } 

    public class TheMissileInput : SpaceTargetInput
    {
        AOEBuilderIndicator aoe1;
        AOEBuilderIndicator aoe2;
        public TheMissileInput (SpaceTarget missile) : base(missile)
        {
            
        }

        public override void SetController(PlayerController c)
        {
            pc = c;
            spaceIndicator = (HexIndicator) pc.im.GetIndicatorOfType("Square", IndicatorType.Hex);
            spaceIndicator.Show();
            aoe1 = (AOEBuilderIndicator) pc.im.GetIndicatorOfType("AOE", IndicatorType.AOEBuilder);
            aoe2 = (AOEBuilderIndicator) pc.im.GetIndicatorOfType("AOE 2", IndicatorType.AOEBuilder);
            aoe1.Reset();
            aoe2.Reset();
            aoe1.Show();
            aoe2.Show();
            aoe1.IndicateRadius(new Vector2Int(0, 0), 1);
            aoe2.IndicateRadius(new Vector2Int(0, 0), 2);
        }

        public override void OnMouseMove(Vector2 pos)
        {
            Space s = pc.RaycastSpace(pos);
            if (s == null) return;
            Vector3 position = s.gameObject.transform.position;
            spaceIndicator.IndicateSquare(position, 1f);
            aoe1.MoveIndicator(position);
            aoe2.MoveIndicator(position);
        }

        public override void HideIndicators()
        {
            base.HideIndicators();
            aoe1?.Hide();
            aoe2?.Hide();
        }

    }
}


