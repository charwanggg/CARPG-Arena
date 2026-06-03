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
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new BeartrapAction(weaponObj, SkillToken, this);
    }

    private class BeartrapAction : SimpleAction, SpaceTarget
    {
        private BeartrapSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 1;
        public override int STMCost => 25;
        public override int TargetRange => 3;
        public override bool IsAttack => true;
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
        private int health => 1;
        private int damage => weaponObj.ATK; 
        public override IActor Actor { get; }
        private List<IActionBit> _bits;
        public override List<IActionBit> Bits
        {
            get
            {
                _bits = new List<IActionBit>();
                return _bits;
            }
        }
        internal BeartrapAction(IWeapon wObj, GameObject t, BeartrapSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
            spawnLocations = new List<Vector2Int>();
        }
        public override IEnumerator ResolveCoroutine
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
            if (onSpace == null && BattleField.InRange(TargetRange, Actor.BoardPosition, location))
            {
                GameObject g = SpawnManager.Instance.InstantiatePrefab(skillObj.BeartrapPrefab);
                Beartrap b = g.GetComponent<Beartrap>();
                b.InitializeBeartrap(Actor, health, damage);
                b.Spawn(location);
            } 
        }

        public override SimpleAction Copy()
        {
            BeartrapAction ret = new BeartrapAction(weaponObj, Token, skillObj);
            return ret;
        }

        private List<Vector2Int> spawnLocations;
        public void TargetSpace(Vector2Int coords)
        {
            if (!spawnLocations.Contains(coords) && currState < 2
            && BattleField.InRange(TargetRange, Actor.ghost.BoardPosition, coords))
            {
                spawnLocations.Add(coords);
                currState++;
            }
        }

        private int currState = 0;
        public override bool isInputComplete => currState == 2;
        public override IInputHandler GetInputHandler()
        {
            return null;
        }
        public override void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    } 
}

