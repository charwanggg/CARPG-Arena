using System.Collections;
using System.Collections.Generic;
using System.IO;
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
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new BeartrapAction(Weapon, SkillToken, this);
    }

    private class BeartrapAction : SkillAction, SpaceTarget, IDamaging, IActionCandidateSource
    {
        public override IChoiceCodec ChoiceCodec => BeartrapCodec.Instance;
        private BeartrapSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 25);
        public override bool IsAttack => true;
        public override int TargetRange => 3;
        private int health => 1;
        public override Actor ActionUser { get; }
        private List<IActionBit> _bits;

        public Vector2Int TargetedSpace => spawnLocations.LastOrDefault();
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
                _bits = new List<IActionBit>();
                return _bits;
            }
        }
        public float Damage(int ind = 0) => ind == 0 ? Weapon.ATK : 0f;
        internal BeartrapAction(IWeapon wObj, GameObject t, BeartrapSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
            SourceSkill = skObj;
            spawnLocations = new List<Vector2Int>();
        }
        public override IEnumerator ResolveCoroutine
        {
            get
            {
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
            if (onSpace == null && BattleField.InRange(TargetRange, ActionUser.BoardPosition, location))
            {
                GameObject g = SpawnManager.Instance.InstantiatePrefab(skillObj.BeartrapPrefab);
                Beartrap b = g.GetComponent<Beartrap>();
                b.InitializeBeartrap(ActionUser, health, Damage());
                b.Spawn(location);
            } 
        }

        public override SimpleAction Copy()
        {
            BeartrapAction ret = new BeartrapAction(Weapon, Token, skillObj);
            return ret;
        }

        private List<Vector2Int> spawnLocations;
        public IReadOnlyList<Vector2Int> TargetedSpaces => spawnLocations;
        public bool CanTargetSpace(Vector2Int coords, ActionPlanningContext context)
        {
            Actor actor = context.Actor ?? ActionUser;
            Space targetSpace = BattleField.Instance.SpaceAt(coords);
            return targetSpace != null
                && targetSpace.onThisSpace == null
                && !spawnLocations.Contains(coords)
                && currState < 2
                && BattleField.InRange(TargetRange, actor.ghost.BoardPosition, coords);
        }

        public void TargetSpace(Vector2Int coords)
        {
            if (!CanTargetSpace(coords, new ActionPlanningContext(ActionUser))) return;

            spawnLocations.Add(coords);
            currState++;
        }

        public IEnumerable<SimpleAction> GenerateCandidates(ActionPlanningContext context)
        {
            Actor actor = context.Actor ?? ActionUser;
            if (actor == null || BattleField.Instance == null) yield break;

            List<Vector2Int> legalSpaces = ActionCandidateGenerator.EnumerateSpaces(
                    actor.ghost.BoardPosition,
                    TargetRange)
                .Where(space => CanTargetSpace(space, context))
                .ToList();

            for (int firstIndex = 0; firstIndex < legalSpaces.Count; firstIndex++)
            {
                for (int secondIndex = firstIndex + 1;
                     secondIndex < legalSpaces.Count;
                     secondIndex++)
                {
                    BeartrapAction candidate = (BeartrapAction)Copy();
                    candidate.TargetSpace(legalSpaces[firstIndex]);
                    candidate.TargetSpace(legalSpaces[secondIndex]);
                    if (candidate.isInputComplete)
                    {
                        yield return candidate;
                    }
                }
            }
        }

        private int currState = 0;
        public override bool isInputComplete => currState == 2;
        public override IInputHandler GetInputHandler()
        {
            return null;
        }
}

    private sealed class BeartrapCodec : IChoiceCodec
    {
        public static readonly BeartrapCodec Instance = new BeartrapCodec();

        // Body: two selected spaces in order, each as signed x and y coordinates.
        public void Write(SimpleAction action, BinaryWriter writer)
        {
            if (action is not BeartrapAction trap || !action.isInputComplete ||
                trap.TargetedSpaces.Count != 2)
                throw new InvalidDataException("Beartrap requires two selected spaces");

            foreach (Vector2Int space in trap.TargetedSpaces)
            {
                writer.Write(space.x);
                writer.Write(space.y);
            }
        }

        public void ReadInto(SimpleAction action, BinaryReader reader)
        {
            if (action is not BeartrapAction trap || action.ActionUser == null ||
                reader.BaseStream.Length - reader.BaseStream.Position != 16)
                throw new InvalidDataException("Invalid Beartrap choice");

            for (int i = 0; i < 2; i++)
            {
                Vector2Int space = new Vector2Int(reader.ReadInt32(), reader.ReadInt32());
                if (!trap.CanTargetSpace(space, new ActionPlanningContext(action.ActionUser)))
                    throw new InvalidDataException("Beartrap space is outside the legal target area");
                trap.TargetSpace(space);
                if (trap.TargetedSpaces.Count != i + 1 || trap.TargetedSpace != space)
                    throw new InvalidDataException("Beartrap rejected a selected space");
            }
            if (!action.isInputComplete)
                throw new InvalidDataException("Beartrap is incomplete after decoding");
        }
    }
}


