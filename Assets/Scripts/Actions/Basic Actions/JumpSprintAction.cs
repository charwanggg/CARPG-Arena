// using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.VFX;
public class JumpSprintAction : SimpleAction, Movement, SpaceTarget
{
    public IReadOnlyList<Vector2Int> SelectedSpaces => new[] { Destination };
    //IACTION
    public override string Name => "Jump Move";
    public override string Description { get; }
    public override int ActionCost => 2;
    public override int STMCost => 10;
    public override int TargetRange => ActionUser.MoveSpeed + 2;
    public override bool IsAttack => false;
    
    public override Actor ActionUser { get; }

    public int spacesLeft {get; private set; }    
    public Vector2Int Starting {get; private set; }
    public Vector2Int Destination {get; private set; }
    public List<Vector2Int> path
    {
        get
        {
            List<Vector2Int> ret = new List<Vector2Int>
            {
                Starting,
                Destination
            };
            return ret;
        }
    }
    //PRIVATE
    private float AmimationMoveSpeed;
    private Vector3 forward;
    public JumpSprintAction(Actor a)
    {
        AmimationMoveSpeed = ((float)a.MoveSpeed) * 2.5f;
        ActionUser = a;
        spacesLeft = a.MoveSpeed + 2;
        Starting = ActionUser.ghost.BoardPosition;
        Destination = ActionUser.ghost.BoardPosition;
    }

    public override List<IActionBit> Bits
    {
        get
        {
            List<IActionBit> ret = new List<IActionBit>();
            ret.Add(new MoveBit(ActionUser, Starting, Destination));
            return ret;
        }
    }
    public override GameObject Token => TokenManager.Instance.MoveToken;
    private List<MoveBit> moves;
    public override SimpleAction Copy()
    {
        return new JumpSprintAction(ActionUser);
    }

    public override bool isInputComplete => true;
    public override IInputHandler GetInputHandler()
    {
        return null;
    }
    public override IEnumerator ResolveCoroutine
    {
        get
        {
            ActionUser.ConsumeSTM(STMCost);
            yield return new WaitForSeconds(0.25f);
            float elapsed = 0f;
            float arcHeight = 4f;
            float time = 1f;
            Vector3 start = BattleField.Instance.BoardToWorldSpace(ActionUser.BoardPosition);
            Vector3 end = BattleField.Instance.BoardToWorldSpace(Destination);

            Bits.ElementAt(0).Resolve(out string info);
            if (info == "fail")
            {
                yield break;
            }

            while (elapsed < time)
            {
                float t = elapsed / time;
                Vector3 linearPos = Vector3.Lerp(start, end, t);
                float yOffset = arcHeight * 4f * (t - t * t);
                ActionUser.ObjectTransform.position = new Vector3(linearPos.x, linearPos.y + yOffset, linearPos.z);

                elapsed += Time.deltaTime;
                yield return null;
            }
            ActionUser.ObjectTransform.position = end;
            yield return new WaitForSeconds(0.5f);
        }
    }

    public void TargetSpace(Vector2Int boardSpace)
    {
        if (BattleField.InRange(spacesLeft, ActionUser.ghost.BoardPosition, boardSpace))
        {
            if (BattleField.Instance.WithinBounds(boardSpace))
            {
                Destination = boardSpace;
            }
        }
        else
        {
            Debug.Log("out of range");
        }
    }
}


