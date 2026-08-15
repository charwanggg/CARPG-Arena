using System.Collections;
using UnityEngine;
public class SpaceTargetInput : IInputHandler
{
    protected SimpleAction action;
    protected PlayerController pc;
    protected const string SpaceIndicatorId = "Dot";
    protected int range;
    public SpaceTargetInput(SpaceTarget spaceTarget)
    {
        action = (SimpleAction) spaceTarget;
        range = action.TargetRange;
    }

    public virtual void FirstInitialize()
    {
        pc.InputPrompts.Show("<sprite name=\"LeftClick\"> Select");
    }

    public virtual void SetController(PlayerController c)
    {
        pc = c;
        pc.Indicators.ShowPoint(
            SpaceIndicatorId,
            pc.AssignedCharacter.ghost.BoardPosition);
        OnMouseMove(pc.mousePosAction.ReadValue<Vector2>());
    }

    protected Space hoveredSpace;
    public virtual void OnMouseDown(Vector2 pos)
    {
        Space s = pc.RaycastSpace(pos);
    }

    public virtual void OnMouseUp(Vector2 pos)
    {   
        Space s = hoveredSpace;
        SimpleAction toAdd = action.Copy();
        if (s == null) return;
        ((SpaceTarget)toAdd).TargetSpace(s.boardPosition);
        pc.AddAction(toAdd);
    }
    public virtual void OnMouseMove(Vector2 pos)
    {
        Space s = pc.RaycastSpace(pos);
        if (s == null) return;
        if (!BattleField.InRange(action.TargetRange, s.boardPosition, pc.AssignedCharacter.ghost.BoardPosition))
        {
            s = SpaceClosestToCursorInRange(pos);
            if (s == null) return;
        }
        hoveredSpace = s;
        pc.Indicators.ShowPoint(SpaceIndicatorId, s.gameObject.transform.position);
    }

    protected Space SpaceClosestToCursorInRange(Vector2 pos)
    {
        Vector2Int origin = pc.AssignedCharacter.ghost.BoardPosition;
        Space closestSpace = null;
        float closestDistance = float.PositiveInfinity;

        foreach (Vector2Int offset in BattleField.Instance.GetAreaOfEffect(action.TargetRange))
        {
            Space candidate = BattleField.Instance.SpaceAt(origin + offset);
            if (candidate == null) continue;

            Vector3 screenPosition = pc.PlayerCamera.main.WorldToScreenPoint(candidate.gameObject.transform.position);
            if (screenPosition.z < 0f) continue;

            float distance = ((Vector2)screenPosition - pos).sqrMagnitude;
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestSpace = candidate;
            }
        }

        return closestSpace;
    }

    public virtual void OnAltUp(Vector2 pos)
    {
        
    }

    public virtual void OnAltDown(Vector2 pos)
    {
        
    }

    public virtual void InitializeInput()
    {
        pc.DefaultInitializeInput(action);
    }

    public virtual void HideIndicators()
    {
        pc?.Indicators.Hide("Default");
        pc?.Indicators.Hide(SpaceIndicatorId);
    }

    public void Enter() {}
    public void Exit() {}
}
