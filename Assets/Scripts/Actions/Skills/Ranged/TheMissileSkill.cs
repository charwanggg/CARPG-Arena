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
        public ICharacter Actor { get; private set; }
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
            _bits = new List<IActionBit>();
            AOEHit centerHit = new AOEHit()
            {
                Actor = this.Actor,
                Damage = damage * 2f,
            };
            centerHit.AddSpace(TargetedSpace); // Center 1x1 area
            _bits.Add(centerHit);

            // Second AIO hitbit: 100% ATK to surrounding 3x3
            AOEHit surroundingHit = new AOEHit()
            {
                Actor = this.Actor,
                Damage = damage,
            };
            _bits.Add(surroundingHit);
            Vector2Int start = new Vector2Int(TargetedSpace.x - 1, TargetedSpace.y - 1);
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    Vector2Int pos = new Vector2Int(start.x + i, start.y + j);
                    if (!BattleField.Instance.WithinBounds(pos)) continue;
                    //if (pos == TargetedSpace) continue; // Skip center
                    surroundingHit.AddSpace(pos);
                }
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
            return null;
        }
        public void HandleInput(PlayerController pc)
        {
            pc.HandleSpaceSelection(this);
        }
        // Implement IHandlesInput.InitializeInput(PlayerController)
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    } 
}
