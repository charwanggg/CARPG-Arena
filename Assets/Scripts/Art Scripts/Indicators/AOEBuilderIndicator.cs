using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AOEBuilderIndicator : Indicator
{
    [SerializeField] private GameObject planePrefab;
    [SerializeField] private float hexRadius = 1f; // center to corner
    [SerializeField] private float height = 1f;
    [SerializeField] private float yOffset = 0.02f;

    private List<Vector2Int> AreaToIndicate;
    private Stack<GameObject> pool = new Stack<GameObject>();

    // Key = hex + edge dir
    private Dictionary<EdgeKey, GameObject> activeIndicators = new();

    private static readonly Vector2Int[] HexDirs =
    {
        new Vector2Int(1, 0),
        new Vector2Int(1, -1),
        new Vector2Int(0, -1),
        new Vector2Int(-1, 0),
        new Vector2Int(-1, 1),
        new Vector2Int(0, 1),
    };

    public void IndicateRadius(Vector2Int origin, int radius)
    {
        AreaToIndicate = BattleField.Instance.GetAreaOfEffect(radius);

        for (int i = 0; i < AreaToIndicate.Count; i++)
            AreaToIndicate[i] += origin;

        BuildIndicator();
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

        Vector3 a = center + GetCorner(edge.dir);
        Vector3 b = center + GetCorner((edge.dir + 1) % 6);

        Vector3 mid = (a + b) * 0.5f;
        mid.y += height * 0.5f + yOffset;

        Vector3 edgeDir = (b - a).normalized;

        plane.transform.position = mid;

        // Assumes quad's local X axis is its width, local Y axis is height
        plane.transform.rotation = Quaternion.LookRotation(Vector3.Cross(edgeDir, Vector3.up), Vector3.up);

        // Width should match edge length, height controls vertical size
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