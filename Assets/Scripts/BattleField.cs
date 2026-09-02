using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class BattleField : MonoBehaviour
{
    [System.Serializable]
    private class TerrainTileData
    {
        public List<Vector2Int> coordinates = new();
    }

    private static BattleField instance;
    public static BattleField Instance
    {
        get => instance;
    }
    public float meter;
    [SerializeField] private int radius;
    [SerializeField] private GameObject tile;
    [SerializeField] private GameObject terrainPrefab;
    [SerializeField] private string filename = "terrain.json";
    private Space[,] board;
    private float xSpacing;
    private float ySpacing;
    public Vector2 xBounds;
    public Vector2 zBounds;
    [SerializeField] private Vector3 offset;

    public static Vector3 Origin => Instance.BoardToWorldSpace(new Vector2Int(0,0));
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

    public static readonly Vector2Int[] AxialDirections =
    {
        new Vector2Int(1, 0),    // E
        new Vector2Int(0, 1),    // NE
        new Vector2Int(-1, 1),   // NW
        new Vector2Int(-1, 0),   // W
        new Vector2Int(0, -1),   // SW
        new Vector2Int(1, -1),   // SE
    };

    public static readonly Dictionary<Vector2Int, float> HexRotations = new()
    {
        { new Vector2Int( 1,  0),   0f   }, // E
        { new Vector2Int( 0,  1), 300f   }, // NE
        { new Vector2Int(-1,  1), 240f   }, // NW
        { new Vector2Int(-1,  0), 180f   }, // W
        { new Vector2Int( 0, -1), 120f   }, // SW
        { new Vector2Int( 1, -1), 60f   }, // SE
    };


    public void CalibrateBattleField()
    {
        int size = radius * 2 + 1;
        board = new Space[size, size];
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            Space s = child.GetComponent<Space>();
            s.CalibrateTile();
            Vector2Int bp = s.boardPosition;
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
            
            board[bp.x + radius, bp.y + radius] = s;
        }
    }

    public void BuildTerrain()
    {
        foreach (Transform child in transform)
        {
            Space s = child.GetComponent<Space>();
            Terrain t = s.gameObject.GetComponentInChildren<Terrain>();
            if (t != null)
            {
                DestroyImmediate(t.gameObject);
            }
            if (s.hasTerrain)
            {
                GameObject terrain = Instantiate(terrainPrefab, s.transform);
                terrain.transform.localScale = Vector3.one * meter;
                s.terrainOnThisSpace = terrain.GetComponent<Terrain>();
            }
        }
    }

    public void ClearTerrain()
    {
        foreach (Transform child in transform)
        {
            Space s = child.GetComponent<Space>();
            Terrain t = s.gameObject.GetComponentInChildren<Terrain>();
            if (t != null)
            {
                DestroyImmediate(t.gameObject);
                s.terrainOnThisSpace = null;
            }
        }
    }

    public void WriteTerrain()
    {
        TerrainTileData terrainTiles = new();

        foreach (Transform child in transform)
        {
            Space space = child.GetComponent<Space>();
            if (space != null && child.GetComponentInChildren<Terrain>(true) != null)
            {
                terrainTiles.coordinates.Add(space.boardPosition);
            }
        }

        string path = Path.Combine(Application.dataPath, filename);
        File.WriteAllText(path, JsonUtility.ToJson(terrainTiles, true));

#if UNITY_EDITOR
        AssetDatabase.Refresh();
#endif

        Debug.Log($"Wrote {terrainTiles.coordinates.Count} terrain tile coordinates to {path}");
    }

    public void ReadTerrain()
    {
        string fileLocation = Path.Combine(Application.dataPath, filename);

        if (string.IsNullOrWhiteSpace(fileLocation) || !File.Exists(fileLocation))
        {
            Debug.LogError($"Terrain file does not exist: {fileLocation}");
            return;
        }

        TerrainTileData terrainTiles = JsonUtility.FromJson<TerrainTileData>(File.ReadAllText(fileLocation));
        if (terrainTiles == null || terrainTiles.coordinates == null)
        {
            Debug.LogError($"Could not read terrain coordinates from {fileLocation}");
            return;
        }

        ClearBattleField();
        InitializeBattleField();
        CalibrateBattleField();

        int terrainCount = 0;
        foreach (Vector2Int coordinate in terrainTiles.coordinates)
        {
            Space space = SpaceAt(coordinate);
            if (space == null)
            {
                Debug.LogWarning($"Terrain coordinate {coordinate} is outside the battlefield and was skipped.");
                continue;
            }

            space.hasTerrain = true;
            terrainCount++;
        }

        BuildTerrain();
        Debug.Log($"Read and built {terrainCount} terrain tiles from {fileLocation}");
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

    private Dictionary<int, List<Vector2Int>> cachedAreaOfEffect;

    public List<Vector2Int> GetAreaOfEffect(int radius)
    {
        if (cachedAreaOfEffect == null)
        {
            cachedAreaOfEffect = new Dictionary<int, List<Vector2Int>>();
        }

        if (!cachedAreaOfEffect.ContainsKey(radius))
        {
            List<Vector2Int> area = new List<Vector2Int>();

            for (int q = -radius; q <= radius; q++)
            {
                int rMin = Mathf.Max(-radius, -q - radius);
                int rMax = Mathf.Min(radius, -q + radius);

                for (int r = rMin; r <= rMax; r++)
                {
                    area.Add(new Vector2Int(q, r));
                }
            }

            cachedAreaOfEffect[radius] = area;
        }

        return cachedAreaOfEffect[radius];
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
        Vector2Int index = boardLoc + new Vector2Int(radius, radius);
        if (index.x < 0 || index.x >= board.GetLength(0) || index.y < 0 || index.y >= board.GetLength(1))
        {
            return null;
        }
        return board[index.x, index.y];
    }
    public Space SpaceAt(int x, int y)
    {
        return board[x + radius, y + radius];
    }

    public Vector3[] GetCorners(Vector2Int boardPosition)
    {
        Vector3 center = BoardToWorldSpace(boardPosition);
        Vector3[] corners = new Vector3[6];

        for (int i = 0; i < corners.Length; i++)
        {
            float angle = (60f * i + 30f) * Mathf.Deg2Rad;
            corners[i] = center + new Vector3(
                meter * Mathf.Cos(angle),
                0f,
                meter * Mathf.Sin(angle)
            );
        }

        return corners;
    }

    public Vector3[] GetDodgePositions(Vector2Int boardPosition, Vector2Int attackerPosition)
    {
        Vector3 center = BoardToWorldSpace(boardPosition);
        Vector3[] corners = GetCorners(boardPosition);
        Vector3[] dodgePositions = new Vector3[12];

        for (int i = 0; i < corners.Length; i++)
        {
            int previousCorner = (i + corners.Length - 1) % corners.Length;
            dodgePositions[i] = corners[i];
            dodgePositions[corners.Length + i] =
                (corners[previousCorner] + corners[i]) * 0.5f;
        }

        for (int direction = 0; direction < AxialDirections.Length; direction++)
        {
            Space adjacentSpace = SpaceAt(
                boardPosition + AxialDirections[direction]);

            if (adjacentSpace == null || adjacentSpace.onThisSpace == null)
                continue;

            int cornerA = (direction + corners.Length - 1) % corners.Length;
            int cornerB = direction;
            int edgeMidpoint = corners.Length + direction;

            dodgePositions[cornerA] =
                (center + dodgePositions[cornerA]) * 0.5f;
            dodgePositions[cornerB] =
                (center + dodgePositions[cornerB]) * 0.5f;
            dodgePositions[edgeMidpoint] =
                (center + dodgePositions[edgeMidpoint]) * 0.5f;
        }

        Vector3 attackerWorldPosition = BoardToWorldSpace(attackerPosition);
        Vector3 directionToAttacker = attackerWorldPosition - center;

        if (directionToAttacker.sqrMagnitude <= Mathf.Epsilon)
            return dodgePositions;

        List<Vector3> positionsAwayFromAttacker = new();

        foreach (Vector3 dodgePosition in dodgePositions)
        {
            Vector3 directionToDodgePosition = dodgePosition - center;

            if (Vector3.Dot(directionToDodgePosition, directionToAttacker) < 0f)
                positionsAwayFromAttacker.Add(dodgePosition);
        }

        return positionsAwayFromAttacker.ToArray();
    }

    public Vector3 BoardToWorldSpace(Vector2Int boardLoc)
    {
        return BoardToWorldSpace(boardLoc.x, boardLoc.y);
    }

    public Vector3 BoardToWorldDirection(Vector2Int boardDir)
    {
        return BoardToWorldSpace(boardDir.x, boardDir.y) - offset;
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

    public bool WithinBounds(Vector2Int boardLoc)
    {
        return SpaceAt(boardLoc) != null;
    }

    public int DistanceBetween(IBoardEntity a, IBoardEntity b)
    {
        return Distance(a.BoardPosition, b.BoardPosition);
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

    /// <summary>
    /// Finds a shortest walkable path between two board positions. When more
    /// than one shortest path exists, the path closest to the straight line
    /// between the positions is preferred.
    /// </summary>
    /// <returns>
    /// A path containing both <paramref name="start"/> and
    /// <paramref name="end"/>. If the destination is blocked, the path ends
    /// at the closest reachable space instead. Returns an empty list when an
    /// unblocked destination cannot be reached.
    /// </returns>
    public List<Vector2Int> FindPath(Vector2Int start, Vector2Int end, bool considerUnits = false)
    {
        List<Vector2Int> noPath = new();

        if (board == null)
        {
            return noPath;
        }

        Space startSpace = SpaceAt(start);
        Space endSpace = SpaceAt(end);
        if (startSpace == null || endSpace == null)
        {
            return noPath;
        }

        // The requesting unit normally occupies its starting space, so it is
        // always valid. Every other occupied or terrain space is impassable.
        if (start == end)
        {
            return new List<Vector2Int> { start };
        }

        bool endBlocked = considerUnits
            ? IsPathBlockedUnit(endSpace)
            : IsPathBlocked(endSpace);

        if (!endBlocked && BattleField.Distance(start, end) == 1)
        {
            return new List<Vector2Int>() {start, end};
        }

        Queue<Vector2Int> frontier = new();
        Dictionary<Vector2Int, int> stepsFromStart = new();
        Dictionary<Vector2Int, float> lineDeviation = new();
        Dictionary<Vector2Int, Vector2Int> previous = new();

        frontier.Enqueue(start);
        stepsFromStart[start] = 0;
        lineDeviation[start] = 0f;

        while (frontier.Count > 0)
        {
            Vector2Int current = frontier.Dequeue();

            // Once the goal's breadth-first level is reached, every possible
            // predecessor on a shortest path has already been evaluated.
            if (stepsFromStart.TryGetValue(end, out int goalStepCount) &&
                stepsFromStart[current] >= goalStepCount)
            {
                break;
            }

            int nextStepCount = stepsFromStart[current] + 1;

            foreach (Vector2Int direction in AxialDirections)
            {
                Vector2Int next = current + direction;
                Space nextSpace = SpaceAt(next);

                if (nextSpace == null)
                {
                    continue;
                }

                bool blocked = IsPathBlocked(nextSpace);
                if (considerUnits)
                {
                    blocked = IsPathBlockedUnit(nextSpace);
                }
                if (next != start && blocked)
                {
                    continue;
                }
                float nextDeviation = lineDeviation[current] +
                    StraightLineDeviation(next, start, end);

                if (!stepsFromStart.TryGetValue(next, out int knownStepCount))
                {
                    stepsFromStart[next] = nextStepCount;
                    lineDeviation[next] = nextDeviation;
                    previous[next] = current;
                    frontier.Enqueue(next);
                }
                else if (knownStepCount == nextStepCount &&
                    nextDeviation < lineDeviation[next] - 0.0001f)
                {
                    // All nodes at the preceding breadth-first level are
                    // evaluated before this node, so this selects the globally
                    // straightest route among paths of the same length.
                    lineDeviation[next] = nextDeviation;
                    previous[next] = current;
                }
            }
        }

        Vector2Int destination = end;
        if (!previous.ContainsKey(destination))
        {
            if (!endBlocked)
            {
                return noPath;
            }

            // The requested destination is occupied or terrain. Choose the
            // reachable space nearest to it, preferring the shortest and then
            // straightest path when several spaces are equally close.
            destination = start;
            foreach (Vector2Int reachable in stepsFromStart.Keys)
            {
                int reachableDistance = Distance(reachable, end);
                int destinationDistance = Distance(destination, end);

                if (reachableDistance < destinationDistance ||
                    reachableDistance == destinationDistance &&
                    (stepsFromStart[reachable] < stepsFromStart[destination] ||
                     stepsFromStart[reachable] == stepsFromStart[destination] &&
                     lineDeviation[reachable] < lineDeviation[destination] - 0.0001f))
                {
                    destination = reachable;
                }
            }

            if (destination == start)
            {
                return new List<Vector2Int> { start };
            }
        }

        List<Vector2Int> path = new() { destination };
        Vector2Int pathPosition = destination;
        while (pathPosition != start)
        {
            pathPosition = previous[pathPosition];
            path.Add(pathPosition);
        }

        path.Reverse();
        return path;
    }

    private static bool IsPathBlocked(Space space)
    {
        return space.onThisSpace is Terrain;
    }

    private static bool IsPathBlockedUnit(Space space)
    {
        return space.onThisSpace != null || space.onThisSpace is Terrain;
    }

    private static float StraightLineDeviation(
        Vector2Int position,
        Vector2Int start,
        Vector2Int end)
    {
        Vector2 startPoint = AxialToCartesian(start);
        Vector2 endPoint = AxialToCartesian(end);
        Vector2 positionPoint = AxialToCartesian(position);
        Vector2 line = endPoint - startPoint;
        float lineLengthSquared = line.sqrMagnitude;

        if (lineLengthSquared <= Mathf.Epsilon)
        {
            return (positionPoint - startPoint).sqrMagnitude;
        }

        float progress = Mathf.Clamp01(
            Vector2.Dot(positionPoint - startPoint, line) / lineLengthSquared);
        Vector2 closestPoint = startPoint + line * progress;
        return (positionPoint - closestPoint).sqrMagnitude;
    }

    private static Vector2 AxialToCartesian(Vector2Int axial)
    {
        return new Vector2(
            Mathf.Sqrt(3f) * (axial.x + axial.y * 0.5f),
            1.5f * axial.y);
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

    public Vector2 AxialToWorldDirection(Vector2Int axial)
    {
        float x = xSpacing * (axial.x + axial.y * 0.5f);
        float z = ySpacing * axial.y;

        return new Vector2(x, z);
    }
}

