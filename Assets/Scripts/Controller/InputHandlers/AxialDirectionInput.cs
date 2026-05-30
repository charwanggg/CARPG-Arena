using System.Collections;
using UnityEngine;
public class AxialDirectionInput : IInputHandler
{
    private AxialAiming action;
    protected PlayerController pc;
    public AxialDirectionInput(AxialAiming action)
    {
        this.action = action;
    }

    protected AOEBuilderIndicator AOEIndicator;
    public virtual void SetController(PlayerController c)
    {
        pc = c;
        AOEIndicator = (AOEBuilderIndicator) pc.im.GetIndicatorOfType("AOE", IndicatorType.AOEBuilder);
        AOEIndicator.Show();
        AimBasedOnInput(pc.mousePosAction.ReadValue<Vector2>());
    }

    public virtual void OnMouseDown(Vector2 pos)
    {
    }

    private Vector2Int currDir;
    public virtual void OnMouseUp(Vector2 pos)
    {   
        action.TargetDirection(currDir);
        pc.PlayerLocksInHovered();
    }
    public virtual void OnMouseMove(Vector2 pos)
    {
        AimBasedOnInput(pos);
    }

    protected void AimBasedOnInput(Vector2 pos)
    {
        currDir = pc.RayCastAxialDirection(pos, pc.AssignedCharacter.ghost.transform.position);
        Debug.Log(currDir);

        Vector3 playerPos = pc.AssignedCharacter.ghost.transform.position;
        AOEIndicator.ResetRotation();
        float rot = BattleField.HexRotations.TryGetValue(currDir, out var r) ? r : 0f;
        AOEIndicator.RotateAround(playerPos, rot); 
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