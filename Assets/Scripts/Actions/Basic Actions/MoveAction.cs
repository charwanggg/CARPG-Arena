using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;
public class MoveAction : SimpleAction, Movement, MovementAim, DisplayableNumber
{
    public override ActionPayload? ToPayload()
    {
        if (ActionUser?.DuelID == null) return null;
        var codec = new MoveActionCodec();
        // Subtypes such as DodgeMove need their own encoding and reconstruction.
        if (GetType() != codec.ActionType) return null;
        using var stream = new System.IO.MemoryStream();
        using var writer = new System.IO.BinaryWriter(stream);
        codec.Write(this, writer);
        return new ActionPayload
        {
            kind = codec.TypeID,
            actorDuelID = ActionUser.DuelID.Value,
            data = stream.ToArray()
        };
    }

    public override string ActionName => "Move";
    public override string Description { get; }
    public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 0);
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
    public MoveAction(Actor a)
    {
        AmimationMoveSpeed = ((float)a.MoveSpeed) * 5f / 3f;
        ActionUser = a;
        moves = new List<MoveBit>();
        mhelper = new MovementHelper(a, a.MoveSpeed);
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
        MoveAction copy = new MoveAction((Hero) ActionUser);
        return copy;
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

    public void Reset()
    {
        moves = new List<MoveBit>();
        Hero h = (Hero) ActionUser;
        mhelper = new MovementHelper(h, h.MoveSpeed);
    }

    public void AddBonusSpaces(int bonus)
    {
        mhelper.AddBonusSpaces(bonus);
    }

    public override IEnumerator ResolveCoroutine
    {
        get
        {
            ActionUser.CharAnimator.PlayAnimByName("Walk");
            ActionUser.FacePosition(Destination);
            yield return mhelper.ResolvePath(0.8f);
            yield return new WaitForSeconds(0.1f);
        }
        
    }
}


