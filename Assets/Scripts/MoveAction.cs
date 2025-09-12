using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;
public class MoveAction : IAction
{
    public string name => "Move";
    public string description { get; private set; }
    public int ActionCost
    {
        get { return 1; }
    }
    public int STMCost => 0;
    public bool IsAttack => false;
    public int metersLeft { get; private set; }
    public ICharacter actor { get; private set; }
    private Vector2Int lastBoardPos;
    private float MoveSpeed;
    public MoveAction(ICharacter a, int meters)
    {
        if (a is Hero)
        {
            MoveSpeed = ((Hero)a).SPD;
        }
        actor = a;
        moves = new List<MoveBit>();
        metersLeft = (int) MoveSpeed / 5;
        lastBoardPos = ((IUnit)a).BoardPosition;
    }
    public List<IActionBit> bits
    {
        get
        {
            List<IActionBit> ret = new List<IActionBit>();
            foreach (MoveBit m in moves)
            {
                ret.Add((IActionBit)m);
            }
            return ret;
        }
    }
    public GameObject Token => TokenManager.Instance.MoveToken;
    private List<MoveBit> moves;
    public bool Add(MoveBit m)
    {
        if (isCrossLane(m))
        {
            if (metersLeft >= 1)
            {
                metersLeft -= 1;
                moves.Add(m);
                lastBoardPos = m.destination;
                return true;
            }
        }
        else if (metersLeft > 0)
        {
            metersLeft--;
            moves.Add(m);
            lastBoardPos = m.destination;
            return true;
        }
        return false;
    }

    private bool isCrossLane(MoveBit m)
    {
        if ((lastBoardPos - m.destination).x != 0)
        {
            return true;
        }
        return false;
    }

    public IAction Copy()
    {
        return null;
    }

    public void RemoveLast()
    {

    }

    public void HandleInput(PlayerController pc)
    {
        pc.HandleMovementInput(this);
    }

    public IEnumerator ResolveCoroutine
    {
        get
        {
            foreach (IActionBit bit in bits)
            {
                string info;
                MoveBit mBit = (MoveBit)bit;
                bit.Resolve(out info);
                float ResolveDuration = 0.2f;
                if (MoveSpeed != 0)
                {
                    ResolveDuration = 1 / MoveSpeed;
                }
                Vector3 start = actor.ObjectTransform.position;
                Vector3 end = BattleField.BoardToWorldSpace(mBit.destination);
                float elapsed = 0f;
                while (elapsed < ResolveDuration)
                {
                    float t = elapsed / ResolveDuration;
                    actor.ObjectTransform.position = Vector3.Lerp(start, end, t);
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                actor.ObjectTransform.position = end;
            }
        }
    }
}