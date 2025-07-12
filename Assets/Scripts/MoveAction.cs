using System.Collections.Generic;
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
    public MoveAction(ICharacter a, int meters)
    {
        actor = a;
        moves = new List<MoveBit>();
        metersLeft = meters;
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

    public void Add(MoveBit m)
    {
        if (metersLeft > 0)
        {
            metersLeft--;
            moves.Add(m);
        }   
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