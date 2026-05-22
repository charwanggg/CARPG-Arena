using System;
using System.Collections;
using UnityEngine;
using UnityEngine.VFX;

public class MoveBit : IActionBit
{
    private IBoardEntity actingEntity;
    public Vector2Int destination { get; private set; }
    public MoveBit(IBoardEntity a, Vector2Int d)
    {
        actingEntity = a;
        destination = d;
    }

    public void Resolve(out string info)
    {
        IBoardEntity onSpace = BattleField.Instance.SpaceAt(destination).onThisSpace;
        Vector2Int start = actingEntity.BoardPosition;
        
        if (onSpace == null) 
        { 
            BattleField.Instance.SpaceAt(start).OnEntityExit(
                    actingEntity, BattleField.Instance.SpaceAt(destination));

            actingEntity.MoveTo(destination, out info);
            
            BattleField.Instance.SpaceAt(destination).OnEntityEnter(
                    actingEntity, BattleField.Instance.SpaceAt(start));
        } 
        else
        {
            if (!onSpace.IsObstacleTo(actingEntity) || actingEntity.IsGhosted)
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
}
