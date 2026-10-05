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
    public Actor ActionUser { get; private set; }
    public MovementHelper(Actor a, int spaces)
    {
        ActionUser = a;
        moves = new List<MoveBit>();
        MaxSpaces = spaces;
        SpacesLeft = spaces;
        Starting = a.ghost.BoardPosition;
        Destination = a.ghost.BoardPosition;
    }
    public bool Add(MoveBit m)
    {
        if (SpacesLeft > 0)
        {
            SpacesLeft--;
            if (moves.Count > 0)
            {
                moves[moves.Count - 1].IsFinalStep = false;
            }
            moves.Add(m);
            Destination = m.destination;
            return true;
        }
        return false;
    }


    public Vector2Int DefaultPathTo(Vector2Int v)
    {
        bool considerUnits = BattleField.Distance(Destination, v) != 1;
        List<Vector2Int> path = BattleField.Instance.FindPath(Destination, v, considerUnits);
        for (int i = 1; i < path.Count; i++)
        {
            Add(new MoveBit(ActionUser, path[i - 1], path[i]));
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

