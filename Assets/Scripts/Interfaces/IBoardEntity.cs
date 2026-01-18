using System.Collections.Generic;
using UnityEngine;


public interface IBoardEntity
{
    Vector2Int BoardPosition { get; }
    Transform ObjectTransform { get; }
    void Spawn(Vector2Int boardLoc);
    void MoveTo(Vector2Int boardLoc);
}

public interface ITargetable : IBoardEntity
{
    int HP {get ;}
    int MaxHealth { get; }
    void HandleGetsHit(HitBit hb);
}