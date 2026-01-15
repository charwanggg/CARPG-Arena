using System.Collections.Generic;
using UnityEngine;


public interface IBoardEntity
{
    Vector2Int BoardPosition { get; }
    void Spawn(Vector2Int boardLoc);
    void MoveTo(Vector2Int boardLoc);
}