using System.Collections.Generic;
using UnityEngine;


public interface IBoardEntity
{
    Vector2Int BoardPosition { get; }
    Transform ObjectTransform { get; }
    // bool IsObstacle {get; }
    bool IsObstacleTo(IBoardEntity entity);
    bool IsGhosted {get; }
    bool canMove {get; }
    void Spawn(Vector2Int boardLoc);
    void MoveTo(Vector2Int boardLoc, out string info);
    void FaceTransform(Transform t);
}

public interface ITargetable : IBoardEntity
{
    int HP {get ;}
    int MaxHP { get; }
    Vector3 GetModelCenter();
    int HandleGetsHit(HitInfo hit); // returns post-mit damage;
    event System.Action<int, int, int> OnHealthChanged; // (current, prev, max)
    event System.Action OnDeath; 
}
