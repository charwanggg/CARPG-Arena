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
            BattleField.Instance.Board[start.x, start.y].OnEntityExit(
                    actingEntity, BattleField.Instance.Board[destination.x, destination.y]);

            actingEntity.MoveTo(destination, out info);
            
            BattleField.Instance.Board[destination.x, destination.y].OnEntityEnter(
                    actingEntity, BattleField.Instance.Board[start.x, start.y]);
        } 
        else
        {
            if (!onSpace.IsObstacleTo(actingEntity) || actingEntity.IsGhosted)
            {
                BattleField.Instance.Board[start.x, start.y].OnEntityExit(
                    actingEntity, BattleField.Instance.Board[destination.x, destination.y]);
                
                actingEntity.MoveTo(destination, out info);

                BattleField.Instance.Board[destination.x, destination.y].OnEntityEnter(
                    actingEntity, BattleField.Instance.Board[start.x, start.y]);
            }
            else
            {
                info = "fail";
            }
        }
    }   
}
