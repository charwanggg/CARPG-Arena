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
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new TheMissileAction(weaponObj, this);
    }

    private class TheMissileAction : SimpleAction, SpaceTarget, RectangleAOE
    {
        private TheMissileSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 5;
        public override int STMCost => 20;
        public override int TargetRange => weaponObj.Range;
        public override bool IsAttack => true;
        public Vector2Int Size => new Vector2Int(3, 3);
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        private float damage => weaponObj.ATK; 
        public override IActor Actor { get; }
        private List<IActionBit> _bits;
        public override List<IActionBit> Bits
        {
            get
            {
                if(_bits == null)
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
                Actor = this.Actor,
                Damage = damage,
            };
            centerHit.AddSpace(TargetedSpace); // Center 1x1 area
            _bits.Add(centerHit);

            //Rad 1 AOE damage
            AOEHit surroundingHit = new AOEHit()
            {
                Actor = this.Actor,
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
                Actor = this.Actor,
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
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }
        public override IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));
                yield return new WaitForSeconds(0.7f);
                string info;
                Bits[0].Resolve(out info);
                Bits[1].Resolve(out info);
                Bits[2].Resolve(out info);
            }
        }

        public override SimpleAction Copy()
        {
            TheMissileAction ret = new TheMissileAction(weaponObj, skillObj);
            ret.TargetSpace(TargetedSpace);
            return ret;
        }

        private Vector2Int TargetedSpace;
        public void TargetSpace(Vector2Int coords)
        {
            if (BattleField.InRange(TargetRange, Actor.ghost.BoardPosition, coords)
                && BattleField.Instance.WithinBounds(coords))
            {
                TargetedSpace = coords;
                CreateBits();
            }
        }
        public override bool isInputComplete => true;
        public override IInputHandler GetInputHandler()
        {
            return new SpaceTargetInput(this);
        }
        // Implement IHandlesInput.InitializeInput(PlayerController)
        public override void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    } 
}

