using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RogueStepSkill : MonoBehaviour, IReactionSkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    public string SkillName => skillData.DisplayName;
    public float stacks { get; private set; }

    public Reaction GetSkillReaction(IWeapon weaponObj)
    {
        return new RogueStepReaction(weaponObj.Owner, this);
    }

    private class RogueStepReaction : Reaction, IHandlesInput, IReactionMovementChoice
    {
        public override ReactionPayload? ToPayload() => BuildMovementPayload(this);

        private readonly RogueStepSkill skillObj;
        private bool moveQueued;
        private int bonusSpaces;
        private DodgeMove dodgeMove;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override string Description => SkillData.ParseDescriptionReaction(skillObj.skillData);
        public int spacesLeft => dodgeMove?.spacesLeft ?? 0;
        public Vector2Int Destination => dodgeMove?.Destination ?? Vector2Int.zero;
        public List<Vector2Int> path => dodgeMove?.path ?? new List<Vector2Int>();

        public RogueStepReaction(Actor reactor, RogueStepSkill skillObj)
        {
            this.Reactor = reactor;
            this.skillObj = skillObj;
            dodgeMove = new DodgeMove(reactor);
            moveQueued = false;
            bonusSpaces = 0;

            Name = skillObj.SkillName;
            ResolutionInfo = "dodge";
            ActionCost = 2;
            STMCost = 20;
            TrueMultiplier = 0f;
            ReactionType = FocusType.Dodge;
        }

        public override List<IHitBit> GetListOfAffectedBits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
        {
            int startIndex = bits.IndexOf(currHB);
            if (startIndex == -1) return new List<IHitBit>();
            List<IHitBit> affected = bits.GetRange(startIndex, bits.Count - startIndex);
            return affected;
        }

        public override void ApplyReactionToHits(IHitBit currHB, List<SimpleAction> actions, List<IHitBit> bits)
        {
            AffectedHitBits = GetListOfAffectedBits(currHB, actions, bits);
            foreach (IHitBit hb in AffectedHitBits)
            {
                hb.SetReaction(this);
            }
            bonusSpaces = AffectedHitBits.Count;
            if (bonusSpaces > 0)
            {
                dodgeMove.AddBonusSpaces(bonusSpaces);
            }
        }
        private int currReact = 0;

        public override IEnumerator ReactionResolveCoroutine
        {
            get
            {
                Reactor.HandleOnDodge();
                Actor attacker = AffectedHitBits[currReact].ActionUser;
                currReact++;
                Reactor.CharAnimator.PlayDodge(attacker);
                DuelManager.Instance.CharacterSpecialStatus(Reactor, "Dodge");
                if (!moveQueued && dodgeMove.IsDeclared)
                {
                    DuelManager.Instance.InsertActionEnd(dodgeMove);
                    moveQueued = true;
                }
                //ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);
                yield return null;
            }
        }

        public bool isInputComplete => true;
        public IInputHandler GetInputHandler()
        {
            return new DodgeMoveInput(dodgeMove);
        }

        public Vector2Int PathTo(Vector2Int destination)
        {
            return dodgeMove.PathTo(destination);
        }

        public bool DeclareMove()
        {
            if (dodgeMove.path.Count <= 1) return false;
            dodgeMove.Declare();
            return true;
        }
}
}
