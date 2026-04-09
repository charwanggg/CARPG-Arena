// using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.VFX;
public class JumpSprintAction : IAction, Movement, SpaceTarget
{
    //IACTION
    public string Name => "Jump Move";
    public string Description { get; private set; }
    public int ActionCost => 2;
    public int STMCost => 10;
    public int TargetRange => 0;
    public bool IsAttack => false;
    public int spacesLeft {get; private set; }
    public ICharacter Actor { get; private set; }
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
    public JumpSprintAction(Hero a)
    {
        AmimationMoveSpeed = ((float)a.MoveSpeed) * 2.5f;
        Actor = a;
        spacesLeft = a.MoveSpeed + 2;
        Starting = Actor.ghost.BoardPosition;
        Destination = Actor.ghost.BoardPosition;
    }

    public List<IActionBit> Bits
    {
        get
        {
            List<IActionBit> ret = new List<IActionBit>();
            ret.Add(new MoveBit(Actor, Destination));
            return ret;
        }
    }
    public GameObject Token => TokenManager.Instance.MoveToken;
    private List<MoveBit> moves;
    public IAction Copy()
    {
        return null;
    }

    public bool isInputComplete => true;
    public IInputHandler GetInputHandler()
    {
        return null;
    }
    public void HandleInput(PlayerController pc)
    {
        pc.HandleSpaceSelection(this);
    }

    public void InitializeInput(PlayerController pc)
    {
        
    }

    public IEnumerator ResolveCoroutine
    {
        get
        {
            Actor.ConsumeSTM(STMCost);
            yield return new WaitForSeconds(0.25f);
            float elapsed = 0f;
            float arcHeight = 4f;
            float time = 1f;
            Vector3 start = BattleField.BoardToWorldSpace(Actor.BoardPosition);
            Vector3 end = BattleField.BoardToWorldSpace(Destination);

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
        if (BattleField.InStepRange(spacesLeft, Actor.ghost.BoardPosition, boardSpace))
        {
            if (BattleField.Instance.WithinBounds(boardSpace))
            {
                Destination = boardSpace;                   
                Actor.ghost.MoveTo(boardSpace);
            }
        }
        else
        {
            Debug.Log("out of range");
        }
    }
}