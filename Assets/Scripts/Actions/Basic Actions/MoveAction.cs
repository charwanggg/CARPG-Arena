using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;
public class MoveAction : SimpleAction, Movement, MovementAim
{
    //IACTION
    public override string Name => "Move";
    public override string Description { get; }
    public override int ActionCost => 1;
    public override int STMCost => 0;
    public override int TargetRange => 0;
    public override bool IsAttack => false;
    public int spacesLeft => mhelper.SpacesLeft;
    public override Actor ActionUser { get; }
    public Vector2Int Destination => mhelper.Destination;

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
    public override GameObject Token => TokenManager.Instance.MoveToken;
    private List<MoveBit> moves;
    public override SimpleAction Copy()
    {
        MoveAction copy = new MoveAction((Hero) ActionUser);
        // foreach (IActionBit b in Bits)
        // {
        //     copy.PathTo(((MoveBit)b).destination);
        // }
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
            if (Bits.Count == 0) yield break;

            ActionUser.CharAnimator.PlayAnimByName("Walk");
            ActionUser.FacePosition(BattleField.Instance.BoardToWorldSpace(Destination));
            float durationPerStep = 0.8f / Bits.Count;

            foreach (IActionBit bit in Bits)
            {
                MoveBit moveBit = (MoveBit)bit;
                moveBit.Resolve(out string info);
                if (info == "fail") yield break;

                Vector3 start = ActionUser.ObjectTransform.position;
                Vector3 end = BattleField.Instance.BoardToWorldSpace(moveBit.destination);
                float elapsed = 0f;
                while (elapsed < durationPerStep)
                {
                    float t = elapsed / durationPerStep;
                    float smoothT = t * t * (3f - 2f * t);
                    ActionUser.ObjectTransform.position = Vector3.Lerp(start, end, smoothT);
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                ActionUser.ObjectTransform.position = end;
            }
            yield return new WaitForSeconds(0.2f);
        }
        
    }
}


