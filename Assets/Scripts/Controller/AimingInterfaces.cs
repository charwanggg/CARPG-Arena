using UnityEngine;
using System.Collections.Generic;

public interface AxialAiming : Originate
{
    Vector2Int SelectedDirection { get; }
    void TargetDirection(Vector2Int dir);
}

public interface AxialSpaceAiming : AxialAiming, SpaceTarget
{
}

public enum TargetType
{
    Anything,
    Enemy,
    Ally,
    AllyAndSelf,
}

public interface SingleTarget
{
    ITargetable Target {get;}
    TargetType TargetType => global::TargetType.Enemy;
    void TargetTargetable(ITargetable target);
}

public interface Originate
{
    // Overrides the ghost position used by normal input. Planning supplies
    // the actor's position in the current search context before targeting.
    void SetOrigin(Vector2Int og);
}

public interface SpaceTarget
{
    Vector2Int TargetedSpace { get; }
    bool CanTargetSpace(Vector2Int coords, ActionPlanningContext context);
    void TargetSpace(Vector2Int coords);
}

public interface MovementAim : Movement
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

public interface EndsTurn
{
    
}

public interface NoRepeat
{
    
}
