using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.VFX;

public class MoveBit : IActionBit
{
    private ICharacter actor;
    private IUnit unit;
    private VisualEffect vfx;
    public Vector2Int destination { get; private set; }
    private int movespeed;
    public MoveBit(ICharacter a, Vector2Int d, int ms)
    {
        actor = a;
        unit = (IUnit)a;
        destination = d;
    }

    public void Resolve(out string info)
    {
        unit.MoveTo(destination);
        info = "success";
    }   
}
