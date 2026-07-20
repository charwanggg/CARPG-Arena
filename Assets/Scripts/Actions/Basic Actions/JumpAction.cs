using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class JumpAction : SimpleAction
{
    public override string Name => "Jump";
    public override string Description { get; }
    public override int ActionCost => 1;
    public override int STMCost => 0;
    public override int TargetRange => 0;
    public override bool IsAttack => false;
    public override Actor ActionUser { get; }
    public override GameObject Token => TokenManager.Instance.MoveToken;

    public JumpAction(Actor a)
    {
        ActionUser = a;
    }

    public override List<IActionBit> Bits
    {
        get
        {
            List<IActionBit> ret = new List<IActionBit>();
            return ret;
        }
    }

    public override SimpleAction Copy()
    {
        return new JumpAction(ActionUser);
    }

    public override bool isInputComplete => true;

    public override IInputHandler GetInputHandler()
    {
        return new JumpInput(ActionUser);
    }

    public void HandleInput(PlayerController pc)
    {

    }
public override IEnumerator ResolveCoroutine
    {
        get
        {
            yield return new WaitForSeconds(0.25f);
            float elapsed = 0f;
            float arcHeight = 1f;
            float time = 1f;
            Vector3 start = ActionUser.ObjectTransform.position;
            while (elapsed < time)
            {
                float t = elapsed / time;
                Vector3 linearPos = start;
                float yOffset = arcHeight * 4f * (t - t * t);
                ActionUser.ObjectTransform.position = new Vector3(linearPos.x, linearPos.y + yOffset, linearPos.z);

                elapsed += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.5f);
        }
    }
}


public class JumpInput : SpaceTargetInput
{
    bool modeIsJumpMove;
    protected Actor actor;
    public JumpInput(Actor a) : base(new JumpMoveAction(a))
    {
        modeIsJumpMove = true;
        actor = a;
    }

    public override void FirstInitialize()
    {
        pc.PlayerCanvas.inputInfo.Open();
        pc.PlayerCanvas.inputInfo.SetText("<sprite name=\"LeftClick\"> Jump   <sprite name=\"RightClick\"> Toggle To Leap");
        
    }

    public override void OnMouseUp(Vector2 pos)
    {
        base.OnMouseUp(pos);
        pc.DefaultInitializeInput(action);
    }

    public override void OnAltUp(Vector2 pos)
    {
        modeIsJumpMove = !modeIsJumpMove;
        if (modeIsJumpMove)
        {
            action = new JumpMoveAction(actor);
            pc.PlayerCanvas.inputInfo.SetText("<sprite name=\"LeftClick\"> Jump   <sprite name=\"RightClick\"> Toggle To Leap");
            pc.DefaultInitializeInput(action);
        }
        else
        {
            action = new JumpSprintAction(actor);
            pc.PlayerCanvas.inputInfo.SetText("<sprite name=\"LeftClick\"> Leap   <sprite name=\"RightClick\"> Toggle To Jump");
            pc.DefaultInitializeInput(action);
        }
        
    }
}


