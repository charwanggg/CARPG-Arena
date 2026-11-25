// using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;
public class SprintAction : SimpleAction, MovementAim, DisplayableNumber
{
    public override IChoiceCodec ChoiceCodec => MoveActionCodec.Instance;

    public override ActionPayload? ToPayload()
    {
        if (ActionUser?.DuelID == null || GetType() != typeof(SprintAction)) return null;
        using var stream = new System.IO.MemoryStream();
        using var writer = new System.IO.BinaryWriter(stream);
        ChoiceCodec.Write(this, writer);
        return new ActionPayload
        {
            actorDuelID = ActionUser.DuelID.Value,
            sourceIndex = -1,
            actionIndex = 1,
            data = stream.ToArray()
        };
    }

    //IACTION
    public override string ActionName => "Sprint";
    public override string Description { get; }
    public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 10);
    public override int TargetRange => 0;
    public override bool IsAttack => false;
    public int spacesLeft => mhelper.SpacesLeft;
    public override Actor ActionUser { get; }
    public Vector2Int Destination => mhelper.Destination;
    public int DisplayedInt => spacesLeft;
    public Color DisplayColor => new Color(0.15f, 1.2f, 2f, 1f);
    public List<Vector2Int> path
    {
        get
        {
            List<Vector2Int> ret = new List<Vector2Int>();
            ret.Add(mhelper.Starting);
            foreach (MoveBit m in mhelper.Moves)
            {
                ret.Add(m.destination);
            }
            return ret;
        }
    }

    //PRIVATE
    private float AmimationMoveSpeed;
    private Vector3 forward;
    private MovementHelper mhelper;
    public SprintAction(Actor a)
    {
        AmimationMoveSpeed = ((float)a.MoveSpeed) * 2.5f;
        ActionUser = a;
        moves = new List<MoveBit>();
        mhelper = new MovementHelper(a, a.MoveSpeed + 2);
    }

    public override List<IActionBit> Bits
    {
        get
        {
            List<IActionBit> ret = new List<IActionBit>();
            foreach (MoveBit m in mhelper.Moves)
            {
                ret.Add((IActionBit)m);
            }
            return ret;
        }
    }
    public override GameObject Token => GeneralInfoManager.Instance.GetToken("Move");
    private List<MoveBit> moves;
    public override SimpleAction Copy()
    {
        return new SprintAction((Hero) ActionUser);
    }

    public override bool isInputComplete => true;

    public override IInputHandler GetInputHandler()
    {
        return new MovementInput(this);
    }
public Vector2Int PathTo(Vector2Int v)
    {
        return mhelper.DefaultPathTo(v);
    }

    public Vector2Int Clear()
    {
        mhelper.Reset();
        return mhelper.Starting;
    }

    public override IEnumerator ResolveCoroutine
    {
        get
        {
            ActionUser.CharAnimator.PlayAnimByName("Sprint");
            ActionUser.FacePosition(Destination);
            yield return mhelper.ResolvePath(0.8f);
            yield return new WaitForSeconds(0.2f);
        }
    }
}


