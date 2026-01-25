using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RogueStepSkill : MonoBehaviour, IReactionSkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Rogue Step";
    public float stacks { get; private set; }

    public IReaction GetSkillReaction(IWeapon weaponObj)
    {
        return new RogueStepReaction(weaponObj.Owner, this);
    }

    private class RogueStepReaction : IReaction, IHandlesInput, Movement
    {
        private readonly Hero reactor;
        private readonly RogueStepSkill skillObj;
        public int ActionCost => 2;
        public int STMCost => 20;
        public float BonusNegation => 0f;
        public float DMGmult => 0f;
        public FocusType ReactionType => FocusType.Dodge;
        private bool moveQueued;
        private int bonusSpaces;
        public string Name => skillObj.SkillName;
        public string ResolutionInfo => skillObj.SkillName;
        private MoveAction dodgeMove;
        public GameObject Token => TokenManager.Instance.DodgeToken;
        public int spacesLeft => dodgeMove?.spacesLeft ?? 0;
        public Vector2Int Destination => dodgeMove?.Destination ?? Vector2Int.zero;
        public List<Vector2Int> path => dodgeMove?.path ?? new List<Vector2Int>();

        public RogueStepReaction(Hero reactor, RogueStepSkill skillObj)
        {
            this.reactor = reactor;
            this.skillObj = skillObj;
            dodgeMove = new MoveAction(reactor);
            moveQueued = false;
            bonusSpaces = 0;
        }

        public void ActivateReaction(HitBit currHB, List<IAction> actions, List<HitBit> bits)
        {
            int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
            if (reactor != null && reactor.DodgeFocus >= focusCost)
            {
                reactor.ConsumeFocus(ReactionType, focusCost);
                reactor.ConsumeSTM(STMCost); 

                bonusSpaces = bits != null ? bits.Count : 0;
                if (bonusSpaces > 0)
                {
                    dodgeMove.AddBonusSpaces(bonusSpaces);
                }

                if (bits != null)
                {
                    foreach (HitBit hb in bits)
                    {
                        hb.SetReaction(this);
                    }
                }

                reactor.ConsumeFocus(FocusType.Dodge, focusCost);
            }
        }

        public IEnumerator ReactionResolveCoroutine
        {
            get
            {
                reactor.HandleOnDodge();
                int r = UnityEngine.Random.Range(0, 2);
                if (r == 0)
                {
                    reactor.CharAnimator.animator.SetTrigger("DodgeL");
                }
                else
                {
                    reactor.CharAnimator.animator.SetTrigger("DodgeR");
                }

                if (!moveQueued)
                {
                    DuelManager.Instance.InsertActionEnd(dodgeMove);
                    moveQueued = true;
                }

                ReactionBangManager.Instance.CreateReactionBang(reactor.ObjectTransform.position, this);
                yield return null;
            }
        }

        public bool isInputComplete => true;

        public void HandleInput(PlayerController pc)
        {
            pc.HandleMovementInput(dodgeMove);
        }
    }
}