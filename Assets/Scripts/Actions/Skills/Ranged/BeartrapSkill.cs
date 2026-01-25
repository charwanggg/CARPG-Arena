using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class BeartrapSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public VisualEffect VFX;
    [SerializeField] public GameObject SkillToken;
    [SerializeField] public GameObject BeartrapPrefab;
    public string SkillName => "Beartrap";
    void Awake()
    {
        
    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new BeartrapAction(weaponObj, SkillToken, this);
    }

    private class BeartrapAction : IAction, SpaceTarget
    {
        private BeartrapSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 1;
        public int STMCost => 25;
        public bool IsAttack => true;
        public int Range => 3;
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
        private int health => 1;
        private int damage => weaponObj.ATK; 
        public ICharacter Actor { get; private set; }

        private List<IActionBit> _bits;
        public List<IActionBit> Bits
        {
            get
            {
                _bits = new List<IActionBit>();
                return _bits;
            }
        }

        // private void CreateBits()
        // {
        //     _bits = new List<IActionBit>();
        //     foreach (Vector2Int spawnLocation in spawnLocations)
        //     {
        //        SpawnBit sb = new SpawnBit(Actor, skillObj.BeartrapPrefab, spawnLocation)
        //        {
        //            Range = new Vector2Int(this.Range, this.Range),
        //        };
        //        _bits.Add(sb);
        //     }
        // }
        internal BeartrapAction(IWeapon wObj, GameObject t, BeartrapSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
            spawnLocations = new List<Vector2Int>();
        }
        public IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                yield return new WaitForSeconds(0.5f);
                foreach (Vector2Int spawn in spawnLocations)
                {
                    SpawnBeartraps(spawn);
                    yield return new WaitForSeconds(0.5f);
                }
            }
        }
        

        private void SpawnBeartraps(Vector2Int location)
        {
            IBoardEntity onSpace = BattleField.Instance.SpaceAt(location).onThisSpace;
            if (onSpace == null && BattleField.InRange(Range, Actor.BoardPosition, location))
            {
                GameObject g = SpawnManager.Instance.InstantiatePrefab(skillObj.BeartrapPrefab);
                Beartrap b = g.GetComponent<Beartrap>();
                b.InitializeBeartrap(Actor, health, damage);
                b.Spawn(location);
            } 
        }

        public IAction Copy()
        {
            BeartrapAction ret = new BeartrapAction(weaponObj, Token, skillObj);
            return ret;
        }

        private List<Vector2Int> spawnLocations;
        public void TargetSpace(Vector2Int coords)
        {
            if (!spawnLocations.Contains(coords) && currState < 2
            && BattleField.InRange(Range, Actor.ghost.boardPosition, coords))
            {
                spawnLocations.Add(coords);
                currState++;
            }
        }

        private int currState = 0;
        public bool isInputComplete => currState == 2;
        public void HandleInput(PlayerController pc)
        {
            pc.HandleSpaceSelection(this);
        }
    } 
}
