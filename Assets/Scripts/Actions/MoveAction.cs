using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;
public class MoveAction : IAction, MovementAim
{
    public string Name => "Move";
    public string Description { get; private set; }
    public int ActionCost => 1;
    public int STMCost => 0;
    public bool IsAttack => false;
    public int spacesLeft { get; private set; }
    private int maxSpaces;
    private Vector2Int starting;
    public ICharacter Actor { get; private set; }
    public Vector2Int Destination { get; private set; }
    private float MoveSpeed;
    private Vector3 forward;
    public MoveAction(Hero a)
    {
        MoveSpeed = ((float)a.SPD) / 3f;
        Actor = a;
        moves = new List<MoveBit>();
        spacesLeft = (int)((Hero)a).SPD / 5;
        maxSpaces = spacesLeft;
        Destination = a.ghost.boardPosition;
        starting = a.ghost.boardPosition;
    }

    public MoveAction(ICharacter a, int spaces, float ms)
    {
        MoveSpeed = ms;
        Actor = a;
        moves = new List<MoveBit>();
        spacesLeft = spaces;
        maxSpaces = spaces;
        Destination = a.ghost.boardPosition;
        starting = a.ghost.boardPosition;
    }
    public List<IActionBit> Bits
    {
        get
        {
            List<IActionBit> ret = new List<IActionBit>();
            foreach (MoveBit m in moves)
            {
                ret.Add((IActionBit)m);
            }
            return ret;
        }
    }
    public GameObject Token => TokenManager.Instance.MoveToken;
    private List<MoveBit> moves;
    public bool Add(MoveBit m)
    {
        if (isCrossLane(m))
        {
            if (spacesLeft >= 1)
            {
                spacesLeft -= 1;
                moves.Add(m);
                Destination = m.destination;
                return true;
            }
        }
        else if (spacesLeft > 0)
        {
            spacesLeft--;
            moves.Add(m);
            Destination = m.destination;
            return true;
        }
        return false;
    }

    private bool isCrossLane(MoveBit m)
    {
        if ((Destination - m.destination).x != 0)
        {
            return true;
        }
        return false;
    }

    public IAction Copy()
    {
        return null;
    }

    public bool isInputComplete => true;
    public void HandleInput(PlayerController pc)
    {
        pc.HandleMovementInput(this);
    }

    public Vector2Int PathTo(Vector2Int v)
    {
        int startY = Destination.y;
        bool broken = false;
        if (BattleField.Instance.isLegalSpace(v))
        {
            if (startY <= v.y)
            {
                for (int i = startY; i < v.y; i++)
                {
                    Vector2Int d = new Vector2Int(Destination.x, i + 1);
                    if (!BattleField.Instance.isLegalSpace(d))
                    {
                        broken = true;
                        break;
                    }
                    Add(new MoveBit(Actor, d));
                }
            }
            else
            {
                for (int i = startY; i > v.y; i--)
                {
                    Vector2Int d = new Vector2Int(Destination.x, i - 1);
                    if (!BattleField.Instance.isLegalSpace(d))
                    {
                        broken = true;
                        break;
                    }
                    Add(new MoveBit(Actor, d));
                }
            }

            int startX = Destination.x;
            if (!broken)
            {
                if (startX <= v.x)
                {
                    for (int i = startX; i < v.x; i++)
                    {
                        Vector2Int d = new Vector2Int(i + 1, Destination.y);
                        if (!BattleField.Instance.isLegalSpace(d))
                        {
                            break;
                        }
                        Add(new MoveBit(Actor, d));
                    }
                }
                else
                {
                    for (int i = startX; i > v.x; i--)
                    {
                        Vector2Int d = new Vector2Int(i - 1, Destination.y);
                        if (!BattleField.Instance.isLegalSpace(d))
                        {
                            break;
                        }
                        Add(new MoveBit(Actor, new Vector2Int(i - 1, Destination.y)));
                    }
                }
            }
        }
        return this.Destination;
    }

    public Vector2Int Clear()
    {
        Destination = Actor.BoardPosition;
        moves = new List<MoveBit>();
        spacesLeft = maxSpaces;
        return starting;
    }

    public IEnumerator ResolveCoroutine
    {
        get
        {
            Actor.CharAnimator.animator.SetBool("isSprinting", true);
            yield return new WaitForSeconds(0.15f);
            foreach (IActionBit bit in Bits)
            {
                string info;
                MoveBit mBit = (MoveBit)bit;
                bit.Resolve(out info);
                float ResolveDuration = 0.2f;
                if (MoveSpeed != 0)
                {
                    ResolveDuration = 1 / MoveSpeed;
                }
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
                
            }
            Actor.CharAnimator.animator.SetBool("isSprinting", false);
            yield return new WaitForSeconds(0.3f);
        }
    }
}