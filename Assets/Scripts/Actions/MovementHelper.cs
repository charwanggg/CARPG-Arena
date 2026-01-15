using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.VFX;

public class MovementHelper
{
    public IReadOnlyList<MoveBit> Moves => moves.AsReadOnly();
    private List<MoveBit> moves;
    public int MaxSpaces { get; private set; } 
    public int SpacesLeft { get; private set; }
    public Vector2Int Starting { get; private set; }
    public Vector2Int Destination { get; private set; }
    public ICharacter Actor { get; private set; }
    public MovementHelper(ICharacter a, int spaces)
    {
        Actor = a;
        moves = new List<MoveBit>();
        MaxSpaces = spaces;
        SpacesLeft = spaces;
        Starting = a.ghost.boardPosition;
        Destination = a.ghost.boardPosition;
    }
    public bool Add(MoveBit m)
    {
        if (isCrossLane(m))
        {
            if (SpacesLeft >= 1)
            {
                SpacesLeft -= 1;
                moves.Add(m);
                Destination = m.destination;
                return true;
            }
        }
        else if (SpacesLeft > 0)
        {
            SpacesLeft--;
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

    public Vector2Int DefaultPathTo(Vector2Int v)
    {
        int startY = Destination.y;
        bool broken = false;
        if (BattleField.Instance.UnitCanMoveTo(v))
        {
            if (startY <= v.y)
            {
                for (int i = startY; i < v.y; i++)
                {
                    Vector2Int d = new Vector2Int(Destination.x, i + 1);
                    if (!BattleField.Instance.UnitCanMoveTo(d))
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
                    if (!BattleField.Instance.UnitCanMoveTo(d))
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
                        if (!BattleField.Instance.UnitCanMoveTo(d))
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
                        if (!BattleField.Instance.UnitCanMoveTo(d))
                        {
                            break;
                        }
                        Add(new MoveBit(Actor, new Vector2Int(i - 1, Destination.y)));
                    }
                }
            }
        }
        return Destination;
    }

    public void AddBonusSpaces(int bonus)
    {
        if (bonus <= 0)
        {
            return;
        }

        MaxSpaces += bonus;
        SpacesLeft += bonus;
    }
    public void Reset() 
    {
        moves.Clear();
        SpacesLeft = MaxSpaces;
        Destination = Starting;
    }
}
