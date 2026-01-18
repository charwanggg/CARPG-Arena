using System;
using System.Collections;
using UnityEngine;
using UnityEngine.VFX;

public class MoveBit : IActionBit
{
    private IBoardEntity entity;
    public Vector2Int destination { get; private set; }
    public MoveBit(IBoardEntity a, Vector2Int d)
    {
        entity = a;
        destination = d;
    }

    public void Resolve(out string info)
    {
        if (BattleField.Instance.SpaceAt(destination))
        {
            
        }
        entity.MoveTo(destination);
        info = "success";
    }   
}
