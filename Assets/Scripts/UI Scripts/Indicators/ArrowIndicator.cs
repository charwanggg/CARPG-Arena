using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ArrowIndicator : Indicator
{
    private const int Sides = 4;
    private const float PointEpsilonSqr = 0.0001f;
    [SerializeField] private Material blue;
    [SerializeField] private Material red;

    public List<Vector3> points = new();
    public float shaftRadius = 0.15f;
    public float cornerRadius = 0.35f;
    public int cornerSegments = 6;
    [SerializeField] private float verticalOffset = 0.3f;
    public Transform arrowHead;

    private readonly List<Vector3> roundedPath = new();
    private readonly List<Vector3> meshVerts = new();
    private readonly List<int> meshTris = new();
    private readonly List<Vector3> flatVerts = new();
    private readonly List<int> flatTris = new();
    private Mesh mesh;
    private float builtShaftRadius = -1f;

    void Start()
    {
    }

    public void SetMovement(Movement m)
    {
        Build(m.path);
    }

    public void Build(List<Vector2Int> boardPoints)
    {
        if (boardPoints == null)
        {
            Build((List<Vector3>)null);
            return;
        }

        List<Vector3> worldPoints = new(boardPoints.Count);
        for (int i = 0; i < boardPoints.Count; i++)
        {
            worldPoints.Add(BattleField.Instance.BoardToWorldSpace(boardPoints[i]));
        }

        Build(worldPoints);
    }

    public void Build()
    {
        Build(points);
    }

    public void AddPoint(Vector3 point)
    {
        points ??= new List<Vector3>();

        if (points.Count > 0 && (points[points.Count - 1] - point).sqrMagnitude <= PointEpsilonSqr)
        {
            return;
        }

        points.Add(point);
        Build(points);
    }

    public void Build(List<Vector3> newPoints)
    {
        UpdatePoints(newPoints);

        if (points == null || points.Count < 2)
        {
            ClearMesh();
            arrowHead.gameObject.SetActive(false);
            return;
        }

        Vector3 arrowDisplacement = points[points.Count - 1] - points[0];
        Vector3 lastDir = points[points.Count - 1] - points[points.Count - 2];
        if (arrowDisplacement.sqrMagnitude <= PointEpsilonSqr ||
            lastDir.sqrMagnitude <= PointEpsilonSqr)
        {
            ClearMesh();
            arrowHead.gameObject.SetActive(false);
            return;
        }

        //points[points.Count - 1] -= lastDir * 0.866025f * BattleField.Instance.meter; 
        

        List<Vector3> newRoundedPath = BuildRoundedPath(points);
        RebuildMesh(newRoundedPath);

        if (arrowHead != null)
        {
            arrowHead.gameObject.SetActive(true);
            arrowHead.position = points[points.Count - 1] + Vector3.up * verticalOffset;
            arrowHead.forward = lastDir;
        }
    }

    private void UpdatePoints(List<Vector3> newPoints)
    {
        if (newPoints == null)
        {
            points?.Clear();
            return;
        }

        if (ReferenceEquals(points, newPoints))
        {
            return;
        }

        points ??= new List<Vector3>(newPoints.Count);

        int preservedCount = GetCommonPointCount(points, newPoints);
        if (points.Count > preservedCount)
        {
            points.RemoveRange(preservedCount, points.Count - preservedCount);
        }

        for (int i = preservedCount; i < newPoints.Count; i++)
        {
            points.Add(newPoints[i]);
        }
    }

    private List<Vector3> BuildRoundedPath(List<Vector3> sourcePoints)
    {
        List<Vector3> path = new();
        Vector3 offset = Vector3.up * verticalOffset;
        path.Add(sourcePoints[0] + offset);

        float radius = Mathf.Max(0f, cornerRadius);
        int steps = Mathf.Max(1, cornerSegments);

        for (int i = 1; i < sourcePoints.Count - 1; i++)
        {
            Vector3 previous = sourcePoints[i - 1] + offset;
            Vector3 corner = sourcePoints[i] + offset;
            Vector3 next = sourcePoints[i + 1] + offset;
            Vector3 intoCorner = corner - previous;
            Vector3 outOfCorner = next - corner;

            float incomingLength = intoCorner.magnitude;
            float outgoingLength = outOfCorner.magnitude;

            if (radius <= Mathf.Epsilon || incomingLength <= Mathf.Epsilon || outgoingLength <= Mathf.Epsilon)
            {
                AddPathPoint(path, corner);
                continue;
            }

            Vector3 incomingDirection = intoCorner / incomingLength;
            Vector3 outgoingDirection = outOfCorner / outgoingLength;

            if (Vector3.Dot(incomingDirection, outgoingDirection) > 0.999f)
            {
                AddPathPoint(path, corner);
                continue;
            }

            float clampedRadius = Mathf.Min(radius, incomingLength * 0.5f, outgoingLength * 0.5f);
            Vector3 curveStart = corner - incomingDirection * clampedRadius;
            Vector3 curveEnd = corner + outgoingDirection * clampedRadius;

            AddPathPoint(path, curveStart);

            for (int step = 1; step < steps; step++)
            {
                float t = step / (float)steps;
                AddPathPoint(path, QuadraticBezier(curveStart, corner, curveEnd, t));
            }

            AddPathPoint(path, curveEnd);
        }
        Vector3 lastDir = sourcePoints[sourcePoints.Count - 1] - sourcePoints[sourcePoints.Count - 2];
        sourcePoints[sourcePoints.Count - 1] -= 0.25f * lastDir * 0.86602f * BattleField.Instance.meter;

        AddPathPoint(path, sourcePoints[sourcePoints.Count - 1] + offset);
        return path;
    }

    private void RebuildMesh(List<Vector3> newRoundedPath)
    {
        if (newRoundedPath.Count < 2)
        {
            roundedPath.Clear();
            ClearMesh();
            return;
        }

        int commonPathCount = Mathf.Approximately(builtShaftRadius, shaftRadius)
            ? GetCommonPointCount(roundedPath, newRoundedPath)
            : 0;
        int firstDirtyRing = Mathf.Max(0, commonPathCount - 1);
        int firstDirtySegment = Mathf.Max(0, firstDirtyRing - 1);

        TrimList(meshVerts, firstDirtyRing * Sides);
        TrimList(meshTris, firstDirtySegment * Sides * 6);
        TrimList(roundedPath, firstDirtyRing);

        for (int i = firstDirtyRing; i < newRoundedPath.Count; i++)
        {
            AppendRing(newRoundedPath, i);
            roundedPath.Add(newRoundedPath[i]);
        }

        for (int i = firstDirtySegment; i < newRoundedPath.Count - 1; i++)
        {
            AppendSegmentTriangles(i);
        }

        ApplyMesh();
        builtShaftRadius = shaftRadius;
    }

    private void AppendRing(List<Vector3> path, int index)
    {
        Vector3 dir;

        if (index == 0)
            dir = (path[1] - path[0]).normalized;
        else if (index == path.Count - 1)
            dir = (path[index] - path[index - 1]).normalized;
        else
            dir = (path[index + 1] - path[index - 1]).normalized;

        Vector3 right = Vector3.Cross(dir, Vector3.up);
        if (right.sqrMagnitude < 0.001f)
            right = Vector3.Cross(dir, Vector3.forward);

        right.Normalize();
        Vector3 up = Vector3.Cross(right, dir).normalized;
        float halfWidth = shaftRadius;

        meshVerts.Add(path[index] + right * halfWidth + up * halfWidth);
        meshVerts.Add(path[index] - right * halfWidth + up * halfWidth);
        meshVerts.Add(path[index] - right * halfWidth - up * halfWidth);
        meshVerts.Add(path[index] + right * halfWidth - up * halfWidth);
    }

    private void AppendSegmentTriangles(int segmentIndex)
    {
        int a = segmentIndex * Sides;
        int b = (segmentIndex + 1) * Sides;

        for (int s = 0; s < Sides; s++)
        {
            int currA = a + s;
            int nextA = a + (s + 1) % Sides;
            int currB = b + s;
            int nextB = b + (s + 1) % Sides;

            meshTris.Add(currA);
            meshTris.Add(currB);
            meshTris.Add(nextA);

            meshTris.Add(nextA);
            meshTris.Add(currB);
            meshTris.Add(nextB);
        }
    }

    private void ApplyMesh()
    {
        mesh ??= new Mesh();
        FlatShade(meshVerts, meshTris, flatVerts, flatTris);

        mesh.Clear();
        mesh.SetVertices(flatVerts);
        mesh.SetTriangles(flatTris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().mesh = mesh;
    }

    private void ClearMesh()
    {
        roundedPath.Clear();
        meshVerts.Clear();
        meshTris.Clear();
        flatVerts.Clear();
        flatTris.Clear();
        builtShaftRadius = -1f;

        if (mesh == null)
        {
            mesh = new Mesh();
            GetComponent<MeshFilter>().mesh = mesh;
        }
        else
        {
            mesh.Clear();
        }
    }

    private int GetCommonPointCount(List<Vector3> oldPoints, List<Vector3> newPoints)
    {
        if (oldPoints == null || newPoints == null) return 0;

        int count = Mathf.Min(oldPoints.Count, newPoints.Count);
        for (int i = 0; i < count; i++)
        {
            if ((oldPoints[i] - newPoints[i]).sqrMagnitude > PointEpsilonSqr)
            {
                return i;
            }
        }

        return count;
    }

    private void TrimList<T>(List<T> list, int count)
    {
        if (list.Count > count)
        {
            list.RemoveRange(count, list.Count - count);
        }
    }

    private Vector3 QuadraticBezier(Vector3 start, Vector3 control, Vector3 end, float t)
    {
        float inverseT = 1f - t;
        return inverseT * inverseT * start + 2f * inverseT * t * control + t * t * end;
    }

    private void AddPathPoint(List<Vector3> path, Vector3 point)
    {
        if (path.Count == 0 || (path[path.Count - 1] - point).sqrMagnitude > 0.0001f)
        {
            path.Add(point);
        }
    }

    private void FlatShade(List<Vector3> sourceVerts, List<int> sourceTris, List<Vector3> targetVerts, List<int> targetTris)
    {
        targetVerts.Clear();
        targetTris.Clear();

        for (int i = 0; i < sourceTris.Count; i++)
        {
            targetVerts.Add(sourceVerts[sourceTris[i]]);
            targetTris.Add(i);
        }
    }
}
