using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class BattleField : MonoBehaviour
{
    private static BattleField instance;
    public static BattleField Instance
    {
        get => instance;
    }
    public float meter;
    [SerializeField] private int radius;
    [SerializeField] private GameObject tile;
    private Space[,] board;
    private float xSpacing;
    private float ySpacing;
    public Vector2 xBounds;
    public Vector2 zBounds;
    [SerializeField] private Vector3 offset;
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

        xSpacing = meter * Mathf.Sqrt(3);
        ySpacing = meter * 1.5f;
    }

    public void CalibrateBattleField()
    {
        int size = radius * 2 + 1;
        board = new Space[size, size];
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            Vector2Int bp = child.GetComponent<Space>().boardPosition;
            if (child.transform.position.x < xBounds.x)
            {
                xBounds.x = child.transform.position.x;
            }
            if (child.transform.position.x > xBounds.y)
            {
                xBounds.y = child.transform.position.x;
            }
            if (child.transform.position.z < zBounds.x)
            {
                zBounds.x = child.transform.position.z;
            }
            if (child.transform.position.z > zBounds.y)
            {
                zBounds.y = child.transform.position.z;
            }
            board[bp.x + radius, bp.y + radius] = child.GetComponent<Space>();
        }
    }
    public void InitializeBattleField()
    {
        xSpacing = meter * Mathf.Sqrt(3);
        ySpacing = meter * 1.5f;

        for (int q = -radius; q <= radius; q++)
        {
            int rMin = Mathf.Max(-radius, -q - radius);
            int rMax = Mathf.Min(radius, -q + radius);

            for (int r = rMin; r <= rMax; r++)
            {
                Vector3 pos = BoardToWorldSpace(q, r);

                GameObject g = Instantiate(tile, this.transform);
                g.GetComponent<Space>().InitializeTile(new Vector2Int(q, r), pos);

                g.name = $"Hex ({q}, {r})";                
            }
        }
    }

    public void ClearBattleField()
    {
#if UNITY_EDITOR
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }
#else
        if (board == null) return;

        foreach (Space s in board)
        {
            if (s != null)
            {
                DestroyImmediate(s.gameObject);
            }
        }
#endif
        board = null;
    }
    public Space SpaceAt(Vector2Int boardLoc)
    {
        return board[boardLoc.x + radius, boardLoc.y + radius];
    }
    public Space SpaceAt(int x, int y)
    {
        return board[x + radius, y + radius];
    }
    public Vector3 BoardToWorldSpace(Vector2Int boardLoc)
    {
        return BoardToWorldSpace(boardLoc.x, boardLoc.y);
    }

    public Vector3 BoardToWorldSpace(int x, int y)
    {
        float xPos = xSpacing * (x + y * 0.5f);
        float zPos = ySpacing * y;
        return new Vector3(xPos, 0f, zPos) + offset;
    }

    public static Vector3 BoardToWorldDelta(Vector2Int changeInPos)
    {
        return new Vector3(BattleField.Instance.meter * changeInPos.y, 0, BattleField.Instance.meter * changeInPos.x);
    }

    public static Vector2Int WorldToBoardSpace(Vector3 worldPosition)
    {
        return new Vector2Int((int)worldPosition.z / (int)BattleField.Instance.meter, (int)(worldPosition.x / BattleField.Instance.meter));
    }

    public bool WithinBounds(Vector2Int boardSpace)
    {
        // if (boardSpace.x < 0 || boardSpace.x >= laneCount || boardSpace.y < 0 || boardSpace.y >= length)
        // {
        //     return false;
        // }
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

    public static int Distance(Vector2Int posA, Vector2Int posB)
    {
        int dq = posA.x - posB.x;
        int dr = posA.y - posB.y;
        return Mathf.Max(Mathf.Abs(dq), Mathf.Abs(dr), Mathf.Abs(dq + dr));
    }

    public static bool InRange(int range, Vector2Int posA, Vector2Int posB)
    {
        int dq = posA.x - posB.x;
        int dr = posA.y - posB.y;
        return Mathf.Max(Mathf.Abs(dq), Mathf.Abs(dr), Mathf.Abs(dq + dr)) <= range;
    }

    public static bool InRange(Vector2Int range, Vector2Int posA, Vector2Int posB)
    {
        return (Mathf.Abs(posA.x - posB.x) <= range.x) && (Mathf.Abs(posA.y - posB.y) <= range.y);
    }

    public static List<Vector2Int> DrawStraightLine(Vector2Int start, Vector2Int end)
    {
        List<Vector2Int> results = new List<Vector2Int>();
        Vector3 startCube = AxialToCube(start);
        Vector3 endCube = AxialToCube(end);

        int distance = Distance(start, end);

        if (distance == 0)
        {
            results.Add(start);
            return results;
        }

        for (int i = 0; i <= distance; i++)
        {
            float t = i / (float)distance;

            Vector3 lerpedCube = Vector3.Lerp(startCube, endCube, t);
            Vector2Int roundedAxial = CubeRoundToAxial(lerpedCube);

            results.Add(roundedAxial);
        }

        return results;
    }

    private static Vector3 AxialToCube(Vector2Int axial)
    {
        int q = axial.x;
        int r = axial.y;
        int s = -q - r;

        return new Vector3(q, r, s);
    }

    private static Vector2Int CubeRoundToAxial(Vector3 cube)
    {
        int q = Mathf.RoundToInt(cube.x);
        int r = Mathf.RoundToInt(cube.y);
        int s = Mathf.RoundToInt(cube.z);

        float qDiff = Mathf.Abs(q - cube.x);
        float rDiff = Mathf.Abs(r - cube.y);
        float sDiff = Mathf.Abs(s - cube.z);

        // Fix the coordinate with the largest rounding error
        // so q + r + s still equals 0.
        if (qDiff > rDiff && qDiff > sDiff)
        {
            q = -r - s;
        }
        else if (rDiff > sDiff)
        {
            r = -q - s;
        }
        else
        {
            s = -q - r;
        }

        return new Vector2Int(q, r);
    }
}

