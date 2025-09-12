using UnityEngine;

public interface CardinalAiming
{
    void TargetDirection(Vector2Int dir);
}

public interface SingleTarget
{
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