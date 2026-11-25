using System.Collections.Generic;
using UnityEngine;
public interface IBoardEntity
{
    int? DuelID { get; }
    void AssignDuelID(int id);
    Vector2Int BoardPosition { get; }
    Transform ObjectTransform { get; }
    Vector3 GetModelCenter();
    // bool IsObstacle {get; }
    bool IsObstacleTo(IBoardEntity entity);
    bool IsGhosted {get; }
    bool canMove {get; }
    void Spawn(Vector2Int boardLoc);
    void VisuallySpawn();
    void MoveTo(Vector2Int boardLoc, out string info);
    void FaceTransform(Transform t);
}

public interface ITargetable : IBoardEntity
{
    int HP {get ;}
    int MaxHP { get; }
    int HandleGetsHit(HitInfo hit); // returns post-mit damage;
    event System.Action<int, int, int> OnHealthChanged; // (current, prev, max)
    event System.Action OnDeath; 
}
