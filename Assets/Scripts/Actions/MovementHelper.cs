using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.VFX;

public class MovementHelper
{
    public IReadOnlyList<MoveBit> Moves => moves.AsReadOnly();
    private List<MoveBit> moves;
    public int MaxSpaces { get; private set; } 
    public int SpacesLeft { get; private set; }
    public Vector2Int Starting { get; private set; }
    public Vector2Int Destination { get; private set; }
    public Actor ActionUser { get; private set; }
    public MovementHelper(Actor a, int spaces)
    {
        ActionUser = a;
        moves = new List<MoveBit>();
        MaxSpaces = spaces;
        SpacesLeft = spaces;
        Starting = a.ghost.BoardPosition;
        Destination = a.ghost.BoardPosition;
    }
    public bool Add(MoveBit m)
    {
        if (SpacesLeft > 0)
        {
            SpacesLeft--;
            if (moves.Count > 0)
            {
                moves[moves.Count - 1].IsFinalStep = false;
            }
            moves.Add(m);
            Destination = m.destination;
            return true;
        }
        return false;
    }


    public Vector2Int DefaultPathTo(Vector2Int v)
    {
        bool considerUnits = BattleField.Distance(Destination, v) != 1;
        List<Vector2Int> path = BattleField.Instance.FindPath(Destination, v, considerUnits);
        for (int i = 1; i < path.Count; i++)
        {
            Add(new MoveBit(ActionUser, path[i - 1], path[i]));
        }
        return Destination;
    }

    public void AddBonusSpaces(int bonus)
    {
        if (bonus <= 0)
        {
            return;
        }

        MaxSpaces += bonus;
        SpacesLeft += bonus;
    }
    public void Reset() 
    {
        moves.Clear();
        SpacesLeft = MaxSpaces;
        Destination = Starting;
    }

    public IEnumerator ResolvePath(float duration)
    {
        if (moves.Count == 0) yield break;

        float elapsed = 0f;
        for (int i = 0; i < moves.Count; i++)
        {
            MoveBit step = moves[i];
            step.Resolve(out string info);
            if (info == "fail") yield break;

            Vector3 start = ActionUser.ObjectTransform.position;
            Vector3 end = BattleField.Instance.BoardToWorldSpace(step.destination);
            while (true)
            {
                // Ease once over the entire path, then locate that progress
                // within this tile segment. Do not restart easing per tile.
                float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
                float smoothT = t * t * (3f - 2f * t);
                float pathProgress = smoothT * moves.Count;
                ActionUser.ObjectTransform.position = Vector3.Lerp(start, end,
                    Mathf.Clamp01(pathProgress - i));
                if (pathProgress >= i + 1) break;

                yield return null;
                elapsed += Time.deltaTime;
            }

            // Finish every successful step, even when one frame spans several
            // tiles. Keeping the same elapsed time lets subsequent steps catch
            // up in this frame without dropping their gameplay effects.
            ActionUser.ObjectTransform.position = end;
        }
    }
}

