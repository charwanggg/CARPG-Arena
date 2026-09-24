using System;
using System.Collections;
using UnityEngine;
using UnityEngine.VFX;

public class MoveBit : IActionBit
{
    private readonly IBoardEntity actingEntity;
    public IBoardEntity ActingEntity => actingEntity;
    public Vector2Int destination { get; }
    public Vector2Int? Starting { get; }
    public bool IsFinalStep { get; set; } = true;

    public MoveBit(IBoardEntity a, Vector2Int d)
        : this(a, a.BoardPosition, d)
    {
    }

    public MoveBit(IBoardEntity a, Vector2Int start, Vector2Int dest)
    {
        actingEntity = a;
        Starting = start;
        destination = dest;
    }

    public MoveBit(IBoardEntity a, Vector2Int dest, bool validateStarting)
    {
        actingEntity = a;
        Starting = validateStarting ? a.BoardPosition : null;
        destination = dest;
    }

    public void Resolve(out string info)
    {
        if (Starting != null && Starting != actingEntity.BoardPosition)
        {
            info = "fail";
            return;
        }

        Space dest = BattleField.Instance.SpaceAt(destination);
        if (dest == null)
        {
            info = "fail";
            return;
        }

        IBoardEntity onSpace = dest.onThisSpace;

        Vector2Int start = actingEntity.BoardPosition;

        bool success = false;
        if (onSpace == null)
        {
            success = true;
        }
        else
        {
            if (onSpace is Terrain || (IsFinalStep && onSpace is Actor))
            {
                success = false;
            }
            else
            {
                bool case1 = !onSpace.IsObstacleTo(actingEntity);
                //Case 3 Self Ghosted
                bool case2 = actingEntity.IsGhosted;

                success = case1 || case2;
            }
        }


        if (success)
        {
            BattleField.Instance.SpaceAt(start).OnEntityExit(
                    actingEntity, BattleField.Instance.SpaceAt(destination));

            actingEntity.MoveTo(destination, out info);
            
            BattleField.Instance.SpaceAt(destination).OnEntityEnter(
                    actingEntity, BattleField.Instance.SpaceAt(start));
        }
        else
        {
            info = "fail";
        }

    }   
}
