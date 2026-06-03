using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RogueStepSkill : MonoBehaviour, IReactionSkillObj
{
    [SerializeField] public AnimationData animData;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Rogue Step";
    public float stacks { get; private set; }

    public Reaction GetSkillReaction(IWeapon weaponObj)
    {
        return new RogueStepReaction(weaponObj.Owner, this);
    }

    private class RogueStepReaction : Reaction, IHandlesInput, Movement
    {

        private readonly RogueStepSkill skillObj;
        private bool moveQueued;
        private int bonusSpaces;
        private MoveAction dodgeMove;
        public override GameObject Token => TokenManager.Instance.DodgeToken;
        public int spacesLeft => dodgeMove?.spacesLeft ?? 0;
        public Vector2Int Destination => dodgeMove?.Destination ?? Vector2Int.zero;
        public List<Vector2Int> path => dodgeMove?.path ?? new List<Vector2Int>();

        public RogueStepReaction(Hero reactor, RogueStepSkill skillObj)
        {
            this.Reactor = reactor;
            this.skillObj = skillObj;
            dodgeMove = new MoveAction(reactor);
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

        public override IEnumerator ReactionResolveCoroutine
        {
            get
            {
                Reactor.HandleOnDodge();
                int r = UnityEngine.Random.Range(0, 2);
                if (r == 0)
                {
                    Reactor.CharAnimator.Animator.SetTrigger("DodgeL");
                }
                else
                {
                    Reactor.CharAnimator.Animator.SetTrigger("DodgeR");
                }

                if (!moveQueued)
                {
                    DuelManager.Instance.InsertActionEnd(dodgeMove);
                    moveQueued = true;
                }

                ReactionBangManager.Instance.CreateReactionBang(Reactor.ObjectTransform.position, this);
                yield return null;
            }
        }

        public bool isInputComplete => true;
        public IInputHandler GetInputHandler()
        {
            return new DodgeMoveInput(dodgeMove);
        }
        public void InitializeInput(PlayerController pc)
        {
            
        }
    }
}