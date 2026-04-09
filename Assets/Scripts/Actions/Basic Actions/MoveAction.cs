using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;
public class MoveAction : IAction, Movement, MovementAim
{
    //IACTION
    public string Name => "Move";
    public string Description { get; private set; }
    public int ActionCost => 1;
    public int STMCost => 0;
    public int TargetRange => 0;
    public bool IsAttack => false;
    public int spacesLeft => mhelper.SpacesLeft;
    public ICharacter Actor { get; private set; }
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
    public MoveAction(Hero a)
    {
        AmimationMoveSpeed = ((float)a.MoveSpeed) * 5f / 3f;
        Actor = a;
        moves = new List<MoveBit>();
        mhelper = new MovementHelper(a, a.MoveSpeed);
    }
    public List<IActionBit> Bits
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
    public GameObject Token => TokenManager.Instance.MoveToken;
    private List<MoveBit> moves;
    public IAction Copy()
    {
        MoveAction copy = new MoveAction((Hero) Actor);
        // foreach (IActionBit b in Bits)
        // {
        //     copy.PathTo(((MoveBit)b).destination);
        // }
        return copy;
    }

    public bool isInputComplete => true;
    public IInputHandler GetInputHandler()
    {
        return new MovementInput(this);
    }
    public void HandleInput(PlayerController pc)
    {
        pc.HandleMovementInput(this);
    }
    public void InitializeInput(PlayerController pc)
    {
        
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
        Hero h = (Hero) Actor;
        mhelper = new MovementHelper(h, h.MoveSpeed);
    }

    public void AddBonusSpaces(int bonus)
    {
        mhelper.AddBonusSpaces(bonus);
    }

    public IEnumerator ResolveCoroutine
    {
        get
        {
            yield return new WaitForSeconds(0.25f);
            Actor.CharAnimator.Animator.SetBool("isSprinting", true);
            yield return new WaitForSeconds(0.15f);
            foreach (IActionBit bit in Bits)
            {
                string info;
                MoveBit mBit = (MoveBit)bit;
                bit.Resolve(out info);
                if (info == "fail")
                {
                    Actor.CharAnimator.Animator.SetBool("isSprinting", false);
                    yield break;
                }
                float ResolveDuration = 0.2f;
                if (AmimationMoveSpeed != 0) ResolveDuration = 1 / AmimationMoveSpeed;


                //Physically Moving the model
                Vector3 start = Actor.ObjectTransform.position;
                Vector3 end = BattleField.BoardToWorldSpace(mBit.destination);
                float elapsed = 0f;

                while (elapsed < ResolveDuration)
                {
                    float t = elapsed / ResolveDuration;
                    Actor.ObjectTransform.position = Vector3.Lerp(start, end, t);
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                Actor.ObjectTransform.position = end;
                
                // if (info == "break")
                // {
                //     Actor.CharAnimator.animator.SetBool("isSprinting", false);
                //     yield break;
                // }
            }
            Actor.CharAnimator.Animator.SetBool("isSprinting", false);
            yield return new WaitForSeconds(0.3f);
        }
    }
}