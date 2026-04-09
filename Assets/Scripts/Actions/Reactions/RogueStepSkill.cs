using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RogueStepSkill : MonoBehaviour, IReactionSkillObj
{
    [SerializeField] public AnimationData animData;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Rogue Step";
    public float stacks { get; private set; }

    public IReaction GetSkillReaction(IWeapon weaponObj)
    {
        return new RogueStepReaction(weaponObj.Owner, this);
    }

    private class RogueStepReaction : IReaction, IHandlesInput, Movement
    {
        public Hero Reactor {get; private set; }
        private readonly RogueStepSkill skillObj;
        public int ActionCost => 2;
        public int STMCost => 20;
        public float BonusNegation => 0f;
        public float DMGmult => 0f;
        public FocusType ReactionType => FocusType.Dodge;
        private bool moveQueued;
        private int bonusSpaces;
        public string Name => skillObj.SkillName;
        public string ResolutionInfo => "dodge";
        private MoveAction dodgeMove;
        public GameObject Token => TokenManager.Instance.DodgeToken;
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
        }

        public bool ActivateReaction(IHitBit currHB, List<IAction> actions, List<IHitBit> bits)
        {
            int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
            if (Reactor != null && Reactor.DodgeFocus >= focusCost)
            {
                Reactor.ConsumeFocus(ReactionType, focusCost);
                Reactor.ConsumeSTM(STMCost); 

                bonusSpaces = bits != null ? bits.Count : 0;
                if (bonusSpaces > 0)
                {
                    dodgeMove.AddBonusSpaces(bonusSpaces);
                }

                if (bits != null)
                {
                    foreach (IHitBit hb in bits)
                    {
                        hb.SetReaction(this);
                    }
                }

                Reactor.ConsumeFocus(FocusType.Dodge, focusCost);
                return true;
            }
            return false;
        }

        public IEnumerator ReactionResolveCoroutine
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
            return null;
        }
        public void HandleInput(PlayerController pc)
        {
            pc.HandleMovementInput(dodgeMove);
        }
        public void InitializeInput(PlayerController pc)
        {
            
        }
    }
}