using UnityEngine;

public class BattleField : MonoBehaviour
{
    private static BattleField instance;
    public static BattleField Instance
    {
        get => instance;
    }
    public int length;
    public float distBetweenLanes;
    public float meter;
    public int laneCount;
    [SerializeField] private GameObject tile;

    //Board[x, y] means on the xth lane and y spaces down the lane.
    private Space[,] board;
    public Space[,] Board => board;
    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    public void InitializeBattleField()
    {
        board = new Space[laneCount, length];
        for (int i = this.transform.childCount - 1; i >= 0; i--)
        {
            Destroy(this.transform.GetChild(i).gameObject);
        }

        for (int i = 0; i < laneCount; i++)
        {
            for (int j = 0; j < length; j++)
            {    
                GameObject g = Instantiate(tile, this.transform);
                g.GetComponent<Space>().InitializeTile(new Vector2Int(i, j));
                board[i, j] = g.GetComponent<Space>();
            }
        }
    }

    // Update is called once per frame
    void Update()
    {

    }

    public Space SpaceAt(Vector2Int boardSpace)
    {
        return Board[boardSpace.x, boardSpace.y];
    }

    public static Vector3 BoardToWorldSpace(Vector2Int boardSpace)
    {
        return BattleField.Instance.Board[boardSpace.x, boardSpace.y].transform.position;
    }

    public static Vector3 BoardToWorldDelta(Vector2Int changeInPos)
    {
        return new Vector3(BattleField.Instance.meter * changeInPos.y, 0, BattleField.Instance.distBetweenLanes * changeInPos.x);
    }

    public static Vector2Int WorldToBoardSpace(Vector3 worldPosition)
    {
        return new Vector2Int((int)worldPosition.z / (int)BattleField.Instance.distBetweenLanes, (int)(worldPosition.x / BattleField.Instance.meter));
    }

    public bool withinBounds(Vector2Int boardSpace)
    {
        if (boardSpace.x < 0 || boardSpace.x >= laneCount || boardSpace.y < 0 || boardSpace.y >= length)
        {
            return false;
        }
        return true;
    }

    public bool WithinBounds(Vector2Int boardSpace)
    {
        if (boardSpace.x < 0 || boardSpace.x >= laneCount || boardSpace.y < 0 || boardSpace.y >= length)
        {
            return false;
        }
        // if (board[boardSpace.x, boardSpace.y].onThisSpace != null)
        // {
        //     return false;
        // }
        return true;
    }

    public Vector2Int DistanceBetween(IBoardEntity a, IBoardEntity b)
    {
        return new Vector2Int(Mathf.Abs(a.BoardPosition.x - b.BoardPosition.x),
        Mathf.Abs(a.BoardPosition.y - b.BoardPosition.y));
    }

    public static bool InStepRange(int step, Vector2Int posA, Vector2Int posB)
    {
        return (Mathf.Abs(posA.x - posB.x) + Mathf.Abs(posA.y - posB.y)) <= step;
    }

    public static bool InRange(int range, Vector2Int posA, Vector2Int posB)
    {
        return (Mathf.Abs(posA.x - posB.x) <= range) && (Mathf.Abs(posA.y - posB.y) <= range);
    }

    public static bool InRange(Vector2Int range, Vector2Int posA, Vector2Int posB)
    {
        return (Mathf.Abs(posA.x - posB.x) <= range.x) && (Mathf.Abs(posA.y - posB.y) <= range.y);
    }
}

