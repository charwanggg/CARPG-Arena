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
            // ActionUser.CharAnimator.Animator.SetBool("isSprinting", true);
            // yield return new WaitForSeconds(0.15f);
            ActionUser.CharAnimator.PlayAnimByName("Walk");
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


