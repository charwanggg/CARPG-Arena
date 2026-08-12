using System;
using System.Collections;
using UnityEngine;
using UnityEngine.VFX;

public class MoveBit : IActionBit
{
    private IBoardEntity actingEntity;
    public Vector2Int destination { get; set; }
    public Vector2Int? starting {get; set;}
    public MoveBit(IBoardEntity a, Vector2Int d)
    {
        actingEntity = a;
        destination = d;
        starting = null;
    }

    public MoveBit(IBoardEntity a, Vector2Int start, Vector2Int dest)
    {
        actingEntity = a;
        starting = start;
        destination = dest;
    }
    public void Resolve(out string info)
    {
        Space dest =  BattleField.Instance.SpaceAt(destination);
        IBoardEntity onSpace = dest.onThisSpace;

        if (starting != null && starting != actingEntity.BoardPosition)
        {
            info = "fail";
            return;
        } 

        Vector2Int start = actingEntity.BoardPosition;

        bool success = false; 
        if (onSpace == null) 
        { 
            success = true;
        } 
        else
        {
            if (onSpace is Terrain)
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
