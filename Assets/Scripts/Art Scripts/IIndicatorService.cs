using UnityEngine;
using System.Collections;
using System.Collections.Generic;
public interface IIndicatorService
{
    void ShowPoint(string id, Vector2Int position);
    void ShowPoint(string id, Vector3 position);

    void ShowTarget(string id, Vector2Int position);
    void SetTargetPressed(string id, bool pressed);
    void SetTargetFast(string id, bool fast);
    void SetTargetColor(string id, IndicatorColor color);

    void ShowMovementPath(string id, Movement movement);
    void ShowPath(string id, IReadOnlyList<Vector2Int> positions);

    void ShowRange(string id, IReadOnlyCollection<Vector2Int> spaces);
    void ShowRadius(string id, Vector2Int origin, int radius);

    void ShowArea(string id, IReadOnlyCollection<Vector2Int> offsets, Vector3 worldOrigin);
    void ShowAreaRadius(
        string id,
        int radius,
        Vector3 worldOrigin);
    void SetAreaRotation(
        string id,
        Vector3 center,
        float angle);
    void ResetAreaRotation(string id);

    void ShowGhost(string id, Vector2Int position);

    void ShowLink(string id, Vector2Int start, Vector2Int end, IndicatorColor color);

    void ShowWorldText(
        string id,
        IWorldTextProvider provider,
        PlayerController controller);

    void Hide(string id);
    void HideAll();
    void Reset(string id);
    void ResetAll();
}