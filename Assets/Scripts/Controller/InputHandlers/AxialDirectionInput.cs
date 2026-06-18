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
        pc.PlayerCanvas.inputInfo.Open();
        pc.PlayerCanvas.inputInfo.SetText("<sprite name=\"LeftClick\"> Confirm");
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
        SimpleAction toAdd = action.Copy();
        ((AxialAiming) toAdd).TargetDirection(currDir);
        pc.AddAction(toAdd);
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

    public virtual void InitializeInput()
    {
    }

    public virtual void HideIndicators()
    {
        AOEIndicator?.Hide();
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
