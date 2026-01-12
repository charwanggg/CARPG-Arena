using System;
using System.Collections;
using UnityEngine;
using UnityEngine.VFX;

public class MoveBit : IActionBit
{
    private ICharacter actor;
    private IUnit unit;
    public Vector2Int destination { get; private set; }
    public MoveBit(ICharacter a, Vector2Int d)
    {
        actor = a;
        unit = (IUnit)a;
        destination = d;
    }

    public void Resolve(out string info)
    {
        if (BattleField.Instance.SpaceAt(destination))
        {
            
        }
        unit.MoveTo(destination);
        info = "success";
    }   
}
