using UnityEngine;

public interface CardinalAiming
{
    void TargetDirection(Vector2Int dir);
}

public interface SingleTarget
{
    ICharacter Target {get;}
    void TargetCharacter(ICharacter character);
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
    int spacesLeft { get; }
    Vector2Int Destination { get; }
}
public interface FrontBackAim
{
    void TargetFrontBack(int dir);
}

public interface EndsTurn
{
    
}