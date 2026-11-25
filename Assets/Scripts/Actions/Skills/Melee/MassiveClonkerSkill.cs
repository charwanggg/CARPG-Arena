using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class MassiveClonkerSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect clonkVFX;
    [SerializeField] public CylinderAuraVFX clonkVFX2;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Massive Clonker";

    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new MassiveClonker(Weapon, this);
    }

    private class MassiveClonker : SkillAction, SpaceTarget, Movement, SingleTarget, IDamaging, IActionCandidateSource
    {
        public override IChoiceCodec ChoiceCodec => MassiveClonkerCodec.Instance;
        private MassiveClonkerSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 2, stm: 25);
        public override bool IsAttack => true;
        public override int TargetRange => 1;
        public float Damage(int ind = 0) => ind == 0 ? 0.8f * Weapon.BD + 0.6f * ActionUser.DFS : 0f;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private Vector2Int? originOverride;
        private Vector2Int Origin => originOverride ?? ActionUser.ghost.BoardPosition;
        private Vector2Int starting;
        private Vector2Int destination;
        private bool hasDestination;
        public Vector2Int Destination => destination;
        public int spacesLeft => 1;
        public Vector2Int TargetedSpace => hasDestination ? destination : Origin;
        public List<Vector2Int> path => hasDestination
            ? new List<Vector2Int> { starting, destination }
            : new List<Vector2Int> { Origin };
        private bool IsForwardHit => hasDestination && Target != null
            && Target.BoardPosition == destination + (destination - starting);
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Move 1 space, then strike an enemy in range 1. If the enemy is in the direction of movement, deal 1.5x damage and stun 3A on hit.");
                desc.AppendLine("Base Damage: 0.8x BD + 0.6x DFS");
                return desc.ToString();
            }
        }
        public override List<IActionBit> Bits
        {
            get
            {
                if (_bits == null)
                {
                    CreateBits();
                }
                return _bits;
            }
        }
        private void CreateBits()
        {
            _bits = new List<IActionBit>();
            if (hasDestination) _bits.Add(new MoveBit(ActionUser, starting, destination));
            SingleTargetHit hb = new SingleTargetHit()
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = Damage() * (IsForwardHit ? 1.5f : 1f),
                Range = TargetRange,
                Target = Target
            };
            _bits.Add(hb);
        }
        internal MassiveClonker(IWeapon wObj, MassiveClonkerSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
            SourceSkill = skObj;
        }

        public bool CanTargetSpace(Vector2Int coords, ActionPlanningContext context)
        {
            Actor actor = context.Actor ?? ActionUser;
            return CanTargetSpace(coords, context.GetPosition(actor), context);
        }

        private bool CanTargetSpace(Vector2Int coords, Vector2Int origin, ActionPlanningContext context)
        {
            return BattleField.Instance.SpaceAt(coords) != null
                && BattleField.Distance(origin, coords) == 1
                && !context.IsOccupied(coords);
        }

        public void TargetSpace(Vector2Int coords)
        {
            TargetSpace(coords, new ActionPlanningContext(ActionUser));
        }

        private void TargetSpace(Vector2Int coords, ActionPlanningContext context)
        {
            if (!CanTargetSpace(coords, Origin, context)) return;
            starting = Origin;
            destination = coords;
            hasDestination = true;
            Target = null;
            _bits = null;
        }

        public void SetOrigin(Vector2Int origin)
        {
            originOverride = origin;
            _bits = null;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.FaceTransform(Target.ObjectTransform);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                yield return new WaitForSeconds(0.4f);

                Vector3 start = ActionUser.ObjectTransform.position;
                Bits[0].Resolve(out string moveInfo);
                if (moveInfo == "fail") yield break;
                Vector3 end = BattleField.Instance.BoardToWorldSpace(destination);
                float elapsed = 0f;

                Transform effect = skillObj.clonkVFX2.transform;
                skillObj.clonkVFX2.FaceWorldX = false;
                effect.SetParent(ActionUser.ObjectTransform, true);
                effect.position = ActionUser.GetModelCenter();
                effect.localRotation = Quaternion.Euler(0, 90f, 0);
                skillObj.clonkVFX2.gameObject.SetActive(true);
                skillObj.clonkVFX2.Play();

                yield return new WaitForSeconds(0.4f);

                while (elapsed < 0.2f)
                {
                    ActionUser.ObjectTransform.position = Vector3.Lerp(start, end, elapsed / 0.2f);
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                ActionUser.ObjectTransform.position = end;
               
                string info = "";
                IActionBit bit = Bits[1];
                bool forwardHit = IsForwardHit;
                ((SingleTargetHit)bit).Damage = Damage() * (forwardHit ? 1.5f : 1f);
                bit.Resolve(out info);

                if (info == "hit")
                {
                    if (forwardHit && Target is Actor a)
                    {
                        a.Stun(3);
                    }
                }

                skillObj.clonkVFX2.PlayReverse();
                
                yield return new WaitForSeconds(0.4f);
                skillObj.clonkVFX2.gameObject.SetActive(false);
                effect.SetParent(skillObj.transform, true);
            }
        }
        public void TargetTargetable(ITargetable target)
        {
            if (target is Actor targetCharacter && targetCharacter.TeamID != ActionUser.TeamID
                && hasDestination && BattleField.InRange(1, destination, target.BoardPosition))
            {
                Target = target;
                CreateBits();
            }
        }

        public override SimpleAction Copy()
        {
            MassiveClonker ret = new MassiveClonker(Weapon, skillObj);
            return ret;
        }
        public IEnumerable<SimpleAction> GenerateCandidates(ActionPlanningContext context)
        {
            Actor actor = context.Actor ?? ActionUser;
            if (actor == null || BattleField.Instance == null) yield break;
            Vector2Int origin = context.GetPosition(actor);
            foreach (Vector2Int direction in BattleField.AxialDirections)
            {
                Vector2Int space = origin + direction;
                if (!CanTargetSpace(space, context)) continue;
                foreach (ITargetable target in ActionCandidateGenerator.EnumerateTargets(actor, space, 1, TargetType.Enemy))
                {
                    MassiveClonker candidate = (MassiveClonker)ActionCandidateGenerator.CopyForContext(this, context);
                    candidate.TargetSpace(space, context);
                    candidate.TargetTargetable(target);
                    if (candidate.isInputComplete) yield return candidate;
                }
            }
        }
        public override bool isInputComplete => hasDestination && Target != null;
        public override IInputHandler GetInputHandler()
        {
            return new MassiveClonkerInput(this);
        }
}

    private class MassiveClonkerInput : IInputHandler, IUndoableInput
    {
        private readonly MassiveClonker action;
        private PlayerController pc;
        private Vector2Int destination;
        private bool hasDestination;
        private ITargetable target;
        private int stage;
        public MassiveClonkerInput(MassiveClonker action) { this.action = action; }
        public bool canUndo => stage == 1;
        public void FirstInitialize() => pc.InputPrompts.Show("<sprite name=\"LeftClick\"> Move");
        public void SetController(PlayerController controller)
        {
            pc = controller;
            stage = 0;
            hasDestination = false;
            pc.Indicators.ShowTarget("SingleTarget", action.ActionUser.BoardPosition);
            pc.Indicators.Hide("SingleTarget");
            OnMouseMove(pc.mousePosAction.ReadValue<Vector2>());
        }
        public void Undo()
        {
            stage = 0;
            target = null;
            pc.Indicators.Hide("SingleTarget");
            pc.Indicators.Hide("Default");
            pc.InputPrompts.UpdateText("<sprite name=\"LeftClick\"> Move");
            OnMouseMove(pc.mousePosAction.ReadValue<Vector2>());
        }
        public void OnMouseDown(Vector2 pos)
        {
            if (stage == 1 && target != null) pc.Indicators.SetTargetPressed("SingleTarget", true);
        }
        public void OnMouseUp(Vector2 pos)
        {
            OnMouseMove(pos);
            if (stage == 0)
            {
                if (!hasDestination) return;
                stage = 1;
                pc.Indicators.Hide("Dot");
                pc.Indicators.ShowRadius("Default", destination, 1);
                pc.InputPrompts.UpdateText("<sprite name=\"LeftClick\"> Strike");
                OnMouseMove(pos);
                return;
            }
            pc.Indicators.SetTargetPressed("SingleTarget", false);
            if (target == null) return;
            MassiveClonker selected = (MassiveClonker)action.Copy();
            selected.TargetSpace(destination);
            selected.TargetTargetable(target);
            if (!selected.isInputComplete) return;
            pc.AddAction(selected);
            Undo();
        }
        public void OnMouseMove(Vector2 pos)
        {
            if (stage == 0)
            {
                Space space = pc.RaycastSpace(pos);
                hasDestination = space != null && action.CanTargetSpace(space.boardPosition,
                    new ActionPlanningContext(action.ActionUser));
                if (hasDestination)
                {
                    destination = space.boardPosition;
                    pc.Indicators.ShowPoint("Dot", destination);
                }
                else pc.Indicators.Hide("Dot");
                return;
            }
            ITargetable hovered = pc.RaycastEnemy(pos);
            target = hovered != null && BattleField.InRange(1, destination, hovered.BoardPosition)
                ? hovered : null;
            if (target != null) pc.Indicators.ShowTarget("SingleTarget", target.BoardPosition);
            else pc.Indicators.Hide("SingleTarget");
        }
        public void InitializeInput() { }
        public void HideIndicators()
        {
            if (pc == null) return;
            pc.Indicators.Hide("Dot");
            pc.Indicators.Hide("Default");
            pc.Indicators.Hide("SingleTarget");
        }
        public void OnAltUp(Vector2 pos) { }
        public void OnAltDown(Vector2 pos) { }
        public void Enter() { }
        public void Exit() { }
    }

    private sealed class MassiveClonkerCodec : IChoiceCodec
    {
        public static readonly MassiveClonkerCodec Instance = new MassiveClonkerCodec();

        // Body: destination x/y followed by target DuelID.
        public void Write(SimpleAction action, BinaryWriter writer)
        {
            if (action is not MassiveClonker || !action.isInputComplete)
                throw new InvalidDataException("Massive Clonker choice is incomplete");

            SpaceTargetCodec.WriteSpace(action, writer);
            SingleTargetCodec.Instance.Write(action, writer);
        }

        public void ReadInto(SimpleAction action, BinaryReader reader)
        {
            if (action is not MassiveClonker)
                throw new InvalidDataException("Massive Clonker choice requires its skill action");

            SpaceTargetCodec.ReadSpace(action, reader, 12);
            SingleTargetCodec.Instance.ReadInto(action, reader);
            if (!action.isInputComplete)
                throw new InvalidDataException("Massive Clonker is incomplete after decoding");
        }
    }
}


