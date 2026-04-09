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
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new KineticBurstAction(weaponObj, this);
    }

    private class KineticBurstAction : IAction, SpaceTarget, RectangleAOE
    {
        private KineticBurstSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => weaponObj.WeaponInfo.baActionCount;
        public int STMCost => 25;
        public int TargetRange => weaponObj.Range;
        public bool IsAttack => true;
        public Vector2Int Size => new Vector2Int(1, 5);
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
        private float damage => weaponObj.AD * 1.25f; 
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
            AOEHit hb = new AOEHit()
            {
                Actor = this.Actor,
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
                Bits.ElementAt(0).Resolve(out info);
            }
        }

        public IAction Copy()
        {
            KineticBurstAction ret = new KineticBurstAction(weaponObj, skillObj);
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
