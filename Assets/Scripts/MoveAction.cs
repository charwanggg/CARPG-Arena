using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MoveAction : IAction
{
    public string name => "Move";
    public string description { get; private set; }
    public int ActionCost
    {
        get { return 1; }
    }
    public int STMCost => 0;
    public bool isAttack => false;
    public int metersLeft { get; private set; }
    public ICharacter actor { get; private set; }
    private Vector2Int lastBoardPos;
    public MoveAction(ICharacter a, int meters)
    {
        actor = a;
        moves = new List<MoveBit>();
        metersLeft = meters;
        lastBoardPos = ((IUnit) a).BoardPosition;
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
    public GameObject token { get; }
    [SerializeField] public GameObject moveToken;
    private List<MoveBit> moves;

    public bool Add(MoveBit m)
    {
        if (isCrossLane(m))
        {
            if (metersLeft >= 5)
            {
                metersLeft -= 5;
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

    private bool isCrossLane(MoveBit m) {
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

    public static void BeginMovingCoroutine(List<Vector2Int> stoppingPoints)
    {

    }
    
}