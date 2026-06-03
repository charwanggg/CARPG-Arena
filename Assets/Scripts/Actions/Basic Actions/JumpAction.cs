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
    public override IActor Actor { get; }
    public override GameObject Token => TokenManager.Instance.MoveToken;

    public JumpAction(IActor a)
    {
        Actor = a;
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
        return new JumpAction(Actor);
    }

    public override bool isInputComplete => true;

    public override IInputHandler GetInputHandler()
    {
        return new JumpInput(Actor);
    }

    public void HandleInput(PlayerController pc)
    {

    }
    public override void InitializeInput(PlayerController pc)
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
            Vector3 start = Actor.ObjectTransform.position;
            while (elapsed < time)
            {
                float t = elapsed / time;
                Vector3 linearPos = start;
                float yOffset = arcHeight * 4f * (t - t * t);
                Actor.ObjectTransform.position = new Vector3(linearPos.x, linearPos.y + yOffset, linearPos.z);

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
    protected IActor actor;
    public JumpInput(IActor a) : base(new JumpMoveAction(a))
    {
        modeIsJumpMove = true;
        actor = a;
    }

    public override void OnAltUp(Vector2 pos)
    {
        modeIsJumpMove = !modeIsJumpMove;
        if (modeIsJumpMove)
        {
            action = new JumpMoveAction(actor);
        }
        else
        {
            action = new JumpSprintAction(actor);
        }
        
    }
}

