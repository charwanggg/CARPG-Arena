// using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;
public class SprintAction : SimpleAction, Movement, MovementAim, DisplayableNumber
{
    //IACTION
    public override string Name => "Move";
    public override string Description { get; }
    public override int ActionCost => 1;
    public override int STMCost => 10;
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
    public override GameObject Token => TokenManager.Instance.MoveToken;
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
            ActionUser.FacePosition(BattleField.Instance.BoardToWorldSpace(Destination));
            //total time is 1s

            float tperBit = 1f / Bits.Count;

            float elapsed = 0f;
            float duration = 0.8f;
            
            float nextT = tperBit;
            int currBitInd = 0;
            MoveBit currBit = (MoveBit) Bits[currBitInd];;
            bool resolveNextIter = true;

            Vector3 start = ActionUser.ObjectTransform.position;
            Vector3 end = ActionUser.ObjectTransform.position;

            while (elapsed < duration)
            {
                if (resolveNextIter)
                {
                    resolveNextIter = false;
                    string info;
                    currBit.Resolve(out info);
                    if (info == "fail")
                    {
                        //ActionUser.CharAnimator.Animator.SetBool("isSprinting", false);
                        break;
                    }
                    start = ActionUser.ObjectTransform.position;
                    end = BattleField.Instance.BoardToWorldSpace(currBit.destination);
                }
                float t = elapsed / duration;
                float smoothT = t * t * (3f - 2f * t);

                float movementT = (smoothT - nextT + tperBit) / tperBit;

                ActionUser.ObjectTransform.position = Vector3.Lerp(start, end, movementT);

                if (smoothT > nextT)
                {
                    currBitInd++;
                    Debug.Log("currBitInd " + currBitInd);
                    currBit = (MoveBit) Bits[currBitInd];
                    nextT += tperBit;
                    resolveNextIter = true;
                }
                elapsed += Time.deltaTime;
                yield return null;
            } 
            yield return new WaitForSeconds(0.2f);
        }
    }
}


