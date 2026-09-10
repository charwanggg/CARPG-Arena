using UnityEngine;
using System.Collections.Generic;

public interface AxialAiming
{
    void TargetDirection(Vector2Int dir);
}

public interface SingleTarget
{
    ITargetable Target {get;}
    void TargetTargetable(ITargetable target);
}

public interface Originate
{
    void SetOrigin(Vector2Int og);
}

public interface SpaceTarget
{
    void TargetSpace(Vector2Int coords);
}

public interface MovementAim
{
    Vector2Int PathTo(Vector2Int coords);
    Vector2Int Clear();
}

public interface Movement
{
    List<Vector2Int> path {get; }
    int spacesLeft { get; }
    Vector2Int Destination { get; }
}
public interface FrontBackAim
{
    void TargetFrontBack(int dir);
}

public interface RectangleAOE
{
    Vector2Int Size {get; }
}

public interface EndsTurn
{
    
}

public interface NoRepeat
{
    
}