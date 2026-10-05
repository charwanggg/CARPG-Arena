using System;
using System.Collections;
using UnityEngine;
public class AxialDirectionInput : IInputHandler
{
    protected AxialAiming axialAim;
    protected SimpleAction action;
    protected PlayerController pc;
    public AxialDirectionInput(AxialAiming axial)
    {
        this.axialAim = axial;
        action = (SimpleAction) axial;
    }

    public virtual void FirstInitialize()
    {
        pc.InputPrompts.Show("<sprite name=\"LeftClick\"> Confirm");
    }

    protected const string AreaIndicatorId = "AOE";
    public virtual void SetController(PlayerController c)
    {
        pc = c;
        pc.Indicators.ShowArea(
            AreaIndicatorId,
            Array.Empty<Vector2Int>(),
            pc.AssignedCharacter.ghost.transform.position);
        AimBasedOnInput(pc.mousePosAction.ReadValue<Vector2>());
    }

    public virtual void OnMouseDown(Vector2 pos)
    {
    }

    protected Vector2Int currDirection;
    public virtual void OnMouseUp(Vector2 pos)
    {   
        SimpleAction toAdd = action.Copy();
        ((Originate)toAdd).SetOrigin(pc.AssignedCharacter.ghost.BoardPosition);
        ((AxialAiming) toAdd).TargetDirection(currDirection);
        pc.AddAction(toAdd);
    }
    public virtual void OnMouseMove(Vector2 pos)
    {
        AimBasedOnInput(pos);
    }

    protected virtual void AimBasedOnInput(Vector2 pos)
    {
        Vector3 playerPos = pc.AssignedCharacter.ghost.transform.position;
        currDirection = pc.RayCastAxialDirection(pos, playerPos);
        float rot = BattleField.HexRotations.TryGetValue(currDirection, out var r) ? r : 0f;
        pc.Indicators.SetAreaRotation(AreaIndicatorId, playerPos, rot);
    }

    public virtual void InitializeInput()
    {
    }

    public virtual void HideIndicators()
    {
        pc?.Indicators.Hide(AreaIndicatorId);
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
