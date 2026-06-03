// using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.VFX;
public class JumpSprintAction : SimpleAction, Movement, SpaceTarget
{
    //IACTION
    public override string Name => "Jump Move";
    public override string Description { get; }
    public override int ActionCost => 2;
    public override int STMCost => 10;
    public override int TargetRange => 0;
    public override bool IsAttack => false;
    public int spacesLeft {get; private set; }
    public override IActor Actor { get; }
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
    public JumpSprintAction(IActor a)
    {
        AmimationMoveSpeed = ((float)a.MoveSpeed) * 2.5f;
        Actor = a;
        spacesLeft = a.MoveSpeed + 2;
        Starting = Actor.ghost.BoardPosition;
        Destination = Actor.ghost.BoardPosition;
    }

    public override List<IActionBit> Bits
    {
        get
        {
            List<IActionBit> ret = new List<IActionBit>();
            ret.Add(new MoveBit(Actor, Destination));
            return ret;
        }
    }
    public override GameObject Token => TokenManager.Instance.MoveToken;
    private List<MoveBit> moves;
    public override SimpleAction Copy()
    {
        return new JumpSprintAction(Actor);
    }

    public override bool isInputComplete => true;
    public override IInputHandler GetInputHandler()
    {
        return null;
    }
    public override void InitializeInput(PlayerController pc)
    {
        
    }

    public override IEnumerator ResolveCoroutine
    {
        get
        {
            Actor.ConsumeSTM(STMCost);
            yield return new WaitForSeconds(0.25f);
            float elapsed = 0f;
            float arcHeight = 4f;
            float time = 1f;
            Vector3 start = BattleField.Instance.BoardToWorldSpace(Actor.BoardPosition);
            Vector3 end = BattleField.Instance.BoardToWorldSpace(Destination);

            Bits.ElementAt(0).Resolve(out _);
            while (elapsed < time)
            {
                float t = elapsed / time;
                Vector3 linearPos = Vector3.Lerp(start, end, t);
                float yOffset = arcHeight * 4f * (t - t * t);
                Actor.ObjectTransform.position = new Vector3(linearPos.x, linearPos.y + yOffset, linearPos.z);

                elapsed += Time.deltaTime;
                yield return null;
            }
            Actor.ObjectTransform.position = end;
            yield return new WaitForSeconds(0.5f);
        }
    }

    public void TargetSpace(Vector2Int boardSpace)
    {
        if (BattleField.InRange(spacesLeft, Actor.ghost.BoardPosition, boardSpace))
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

