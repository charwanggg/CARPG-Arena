using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AOEBuilderIndicator : Indicator
{
    [SerializeField] private GameObject planePrefab;
    private float hexRadius => BattleField.Instance.meter;
    [SerializeField] private float height = 1f;
    [SerializeField] private float yOffset = 0.02f;

    private List<Vector2Int> AreaToIndicate;
    private Stack<GameObject> pool = new Stack<GameObject>();

    // Key = hex + edge dir
    private Dictionary<EdgeKey, GameObject> activeIndicators = new();

    void Awake()
    {
        this.transform.position = BattleField.Instance.BoardToWorldSpace(new Vector2Int(0, 0));
    }

    private static readonly Vector2Int[] HexDirs =
    {
        new Vector2Int(1, 0),    // E
        new Vector2Int(0, 1),    // NE
        new Vector2Int(-1, 1),   // NW
        new Vector2Int(-1, 0),   // W
        new Vector2Int(0, -1),   // SW
        new Vector2Int(1, -1),   // SE
    };

    public void IndicateRadius(Vector2Int origin, int radius)
    {
        AreaToIndicate = BattleField.Instance.GetAreaOfEffect(radius);
        for (int i = 0; i < AreaToIndicate.Count; i++)
            AreaToIndicate[i] += origin;

        BuildIndicator();
    }

    public void AddSpace(Vector2Int boardLoc)
    {
        if (AreaToIndicate == null) AreaToIndicate = new List<Vector2Int>();
        AreaToIndicate.Add(boardLoc);
    }

    public void ResetRotation()
    {
        this.transform.eulerAngles = Vector3.zero;
    }
    

    public void RotateAround(Vector3 center, float angle)
    {
        //angle = angle - this.transform.rotation.eulerAngles.y;
        this.transform.RotateAround(center, Vector3.up, angle);
    }

    public override void MoveIndicator(Vector3 pos)
    {
        this.transform.position = pos;
    }

    public void BuildIndicator()
    {
        if (AreaToIndicate == null) return;

        HashSet<Vector2Int> area = new HashSet<Vector2Int>(AreaToIndicate);
        HashSet<EdgeKey> wantedEdges = new HashSet<EdgeKey>();

        foreach (Vector2Int hex in area)
        {
            for (int dir = 0; dir < 6; dir++)
            {
                Vector2Int neighbor = hex + HexDirs[dir];

                // Skip shared/internal edges
                if (area.Contains(neighbor))
                    continue;

                wantedEdges.Add(new EdgeKey(hex, dir));
            }
        }

        // Remove old indicators that are no longer needed
        List<EdgeKey> toRemove = new List<EdgeKey>();

        foreach (var pair in activeIndicators)
        {
            if (!wantedEdges.Contains(pair.Key))
            {
                pair.Value.SetActive(false);
                pool.Push(pair.Value);
                toRemove.Add(pair.Key);
            }
        }

        foreach (EdgeKey key in toRemove)
            activeIndicators.Remove(key);

        // Add/update wanted edges
        foreach (EdgeKey edge in wantedEdges)
        {
            GameObject plane;

            if (!activeIndicators.TryGetValue(edge, out plane))
            {
                plane = GetPlaneFromPool();
                activeIndicators.Add(edge, plane);
            }

            PositionPlane(edge, plane);
        }
    }

    private GameObject GetPlaneFromPool()
    {
        GameObject plane;

        if (pool.Count > 0)
        {
            plane = pool.Pop();
        }
        else
        {
            plane = Instantiate(planePrefab, this.transform);
        }

        plane.SetActive(true);
        return plane;
    }

    private void PositionPlane(EdgeKey edge, GameObject plane)
    {
        Vector3 center = BattleField.Instance.BoardToWorldSpace(edge.hex);

        // Direction -> outer edge corners:
        // E  = corner 5 to 0
        // NE = corner 0 to 1
        // NW = corner 1 to 2
        // W  = corner 2 to 3
        // SW = corner 3 to 4
        // SE = corner 4 to 5
        int cornerA = (edge.dir + 5) % 6;
        int cornerB = edge.dir;

        Vector3 a = center + GetCorner(cornerA);
        Vector3 b = center + GetCorner(cornerB);

        Vector3 mid = (a + b) * 0.5f;
        //mid.y += height * 0.5f;

        Vector3 edgeDir = (b - a).normalized;

        plane.transform.position = mid;

        // Quad local X = edge width, local Y = vertical height
        Vector3 outward = (mid - center).normalized;
        plane.transform.rotation = Quaternion.LookRotation(outward, Vector3.up);

        plane.transform.position = plane.transform.position + Vector3.up * yOffset;

        float edgeLength = Vector3.Distance(a, b);
        plane.transform.localScale = new Vector3(edgeLength, height, 1f);
    }

    private Vector3 GetCorner(int i)
    {
        // Pointy-top hex. Use -30 offset if your hex is flat-top.
        float angleDeg = 60f * i + 30f;
        float angleRad = angleDeg * Mathf.Deg2Rad;

        return new Vector3(
            hexRadius * Mathf.Cos(angleRad),
            0f,
            hexRadius * Mathf.Sin(angleRad)
        );
    }

    public override void Reset()
    {
        foreach (GameObject obj in activeIndicators.Values)
        {
            obj.SetActive(false);
            pool.Push(obj);
        }
        activeIndicators.Clear();
        AreaToIndicate = null;
        this.transform.position = BattleField.Instance.BoardToWorldSpace(new Vector2Int(0, 0));
    }

    private readonly struct EdgeKey
    {
        public readonly Vector2Int hex;
        public readonly int dir;

        public EdgeKey(Vector2Int hex, int dir)
        {
            this.hex = hex;
            this.dir = dir;
        }
    }
}
