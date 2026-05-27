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
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new TheMissileAction(weaponObj, this);
    }

    private class TheMissileAction : IAction, SpaceTarget, RectangleAOE
    {
        private TheMissileSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 5;
        public int STMCost => 20;
        public int TargetRange => weaponObj.Range;
        public bool IsAttack => true;
        public Vector2Int Size => new Vector2Int(3, 3);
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
        private float damage => weaponObj.ATK; 
        public IActor Actor { get; private set; }
        private List<IActionBit> _bits;
        public List<IActionBit> Bits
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
        public IEnumerator ResolveCoroutine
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

        public IAction Copy()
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
        public bool isInputComplete => true;
        public IInputHandler GetInputHandler()
        {
            return new SpaceTargetInput(this);
        }
        // Implement IHandlesInput.InitializeInput(PlayerController)
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    } 
}
