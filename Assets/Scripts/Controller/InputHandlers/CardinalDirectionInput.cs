using System.Collections;
using UnityEngine;
public class CardinalDirectionInput : IInputHandler
{
    private CardinalAiming action;
    private PlayerController pc;
    public CardinalDirectionInput(CardinalAiming action)
    {
        this.action = action;
    }

    private AOEBuilderIndicator AOEIndicator;
    public virtual void SetController(PlayerController c)
    {
        pc = c;
        AOEIndicator = (AOEBuilderIndicator) pc.im.GetIndicatorOfType("AOE", IndicatorType.AOEBuilder);
        AOEIndicator.Show();
    }

    public virtual void OnMouseDown(Vector2 pos)
    {
    }

    private Vector2Int currDir;
    public virtual void OnMouseUp(Vector2 pos)
    {   
        action.TargetDirection(currDir);
        pc.PlayerLocksInHovered();
        // AOEIndicator.HideAfterDelay(0.5f);
    }
    public virtual void OnMouseMove(Vector2 pos)
    {
        //Try Hover
        currDir = pc.RayCastCardinalDirection(pos, pc.AssignedCharacter.ghost.transform.position);

        Vector3 playerPos = pc.AssignedCharacter.ghost.transform.position;

        if (action is RectangleAOE rect)
        {
            Vector2Int size = rect.Size;
            Vector3 position = playerPos + Vector3.right * (size.y / 2f * BattleField.Instance.meter - BattleField.Instance.meter * 0.5f);

            switch ((currDir.x, currDir.y))
            {
                // case (0, 1): AOEIndicator.SquareRotateAround(playerPos, 0); break;
                // case (-1, 0): AOEIndicator.SquareRotateAround(playerPos, 90);break;
                // case (0, -1): AOEIndicator.SquareRotateAround(playerPos, 180); break;
                // case (1, 0): AOEIndicator.SquareRotateAround(playerPos, 270); break;
                default: break;
            }
        }
    }
    
    public virtual void OnAltUp(Vector2 pos)
    {
        
    }
    public virtual void OnAltDown(Vector2 pos)
    {
        
    }
    public void Enter() {}
    public void Exit() {}
}