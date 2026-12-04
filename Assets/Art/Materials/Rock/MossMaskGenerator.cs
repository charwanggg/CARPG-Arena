using System;
using System.Collections.Generic;
using UnityEngine;

public class MossMaskGenerator : MonoBehaviour
{
    [SerializeField] private MeshRenderer targetMesh;
    [Tooltip("World-space direction. Use (0, 1, 0) for moss on upward-facing surfaces.")]
    [SerializeField] private Vector3 MossDirection = new Vector3(0, 1, 0);
    [SerializeField] private string filename;
    [SerializeField] private Vector2 pixelDimensions;

    [SerializeField] private float MossRadius;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public Texture2D GenerateMossMask()
    {
        Mesh mesh = targetMesh.GetComponent<MeshFilter>().sharedMesh;
        int width = (int) pixelDimensions.x;
        int height = (int) pixelDimensions.y;
        Vector3 mossDirection = MossDirection.normalized;
        Matrix4x4 normalToWorld = targetMesh.transform.worldToLocalMatrix.transpose;
        float mossRadius = MossRadius;

        Vector3[] vertices = mesh.vertices;
        Vector2[] uv = mesh.uv;
        int[] triangles = mesh.triangles;    

        if (uv.Length != vertices.Length)
            throw new ArgumentException("The mesh needs UV0 coordinates for every vertex.");

        int faceCount = triangles.Length / 3;
        var red = new byte[checked(width * height)];
        var strength = new float[faceCount];
        var valid = new bool[faceCount];

        var positionIds = new Dictionary<Vector3, int>();
        var vertexId = new int[vertices.Length];
        var pixelUV = new Vector2[vertices.Length];

        //Builds quick access for vertex positions;
        for (int i = 0; i < vertices.Length; i++)
        {
            if (!positionIds.TryGetValue(vertices[i], out int id))
            {
                id = positionIds.Count;
                positionIds.Add(vertices[i], id);
            }

            vertexId[i] = id;
            pixelUV[i] = new Vector2(uv[i].x * width, uv[i].y * height);
        }

        var edges = new Dictionary<(int, int), List<int>>();
        var faceEdges = new (int, int)[faceCount, 3];

        float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        for (int face = 0; face < faceCount; face++)
        {
            int start = 3 * face;
            int a = triangles[start];
            int b = triangles[start + 1];
            int c = triangles[start + 2];

            Vector3 localNormal = Vector3.Cross(vertices[b] - vertices[a],
                                                vertices[c] - vertices[a]);
            Vector3 normal = normalToWorld.MultiplyVector(localNormal);
            float normalLength = normal.magnitude;
            if (normalLength == 0f ||
                Cross(pixelUV[b] - pixelUV[a], pixelUV[c] - pixelUV[a]) == 0f)
                //Checks if Triangle Covers a negligble area pixel scale wise
                continue;
            
            valid[face] = true;
            strength[face] = Mathf.Clamp01(Vector3.Dot(normal / normalLength, mossDirection));

            for (int side = 0; side < 3; side++)
            {
                int u = vertexId[triangles[start + side]];
                int v = vertexId[triangles[start + (side + 1) % 3]];
                var key = (Math.Min(u, v), Math.Max(u, v));
                faceEdges[face, side] = key;

                if (!edges.TryGetValue(key, out var incident))
                    edges.Add(key, incident = new List<int>());
                incident.Add(face);
            }
        }


        // Each shared edge sample has one ID and a separate UV position on
        // each incident face. Crossing a UV seam therefore costs zero pixels.
        var samplesOnFace = new List<(int id, Vector2 point)>[faceCount];
        var sampleUses = new List<List<(int face, Vector2 point)>>();

        for (int face = 0; face < faceCount; face++)
            samplesOnFace[face] = new List<(int, Vector2)>();

        if (mossRadius > 0f)
        {
            foreach (var entry in edges)
            {
                if (entry.Value.Count < 2)
                    continue;

                var sides = new List<(int face, Vector2 from, Vector2 to)>();
                float longest = 0f;

                foreach (int face in entry.Value)
                {
                    int side = 0;
                    while (!faceEdges[face, side].Equals(entry.Key))
                        side++;

                    int a = triangles[3 * face + side];
                    int b = triangles[3 * face + (side + 1) % 3];
                    if (vertexId[a] != entry.Key.Item1)
                    {
                        (a, b) = (b, a);
                    }
                        
                    sides.Add((face, pixelUV[a], pixelUV[b]));
                    longest = Mathf.Max(longest, Vector2.Distance(pixelUV[a], pixelUV[b]));
                }

                int steps = Mathf.Max(1, Mathf.CeilToInt(longest));
                for (int step = 0; step <= steps; step++)
                {
                    int id = sampleUses.Count;
                    var uses = new List<(int face, Vector2 point)>(sides.Count);
                    sampleUses.Add(uses);

                    foreach (var side in sides)
                    {
                        Vector2 p = Vector2.Lerp(side.from, side.to, step / (float)steps);
                        uses.Add((side.face, p));
                        samplesOnFace[side.face].Add((id, p));
                    }
                }
            }
        }

        // Paint either a face's base value or a fade entering at an edge sample.
        void Paint(int face, float value, bool fade, Vector2 entryPoint, float traveled)
        {
            Vector2 a = pixelUV[triangles[3 * face]];
            Vector2 b = pixelUV[triangles[3 * face + 1]];
            Vector2 c = pixelUV[triangles[3 * face + 2]];
            Vector2 lo = Vector2.Min(a, Vector2.Min(b, c));
            Vector2 hi = Vector2.Max(a, Vector2.Max(b, c));

            if (fade)
            {
                Vector2 reach = Vector2.one * (mossRadius - traveled);
                lo = Vector2.Max(lo, entryPoint - reach);
                hi = Vector2.Min(hi, entryPoint + reach);
            }

            int x0 = Mathf.Max(0, Mathf.CeilToInt(lo.x - 0.5f));
            int y0 = Mathf.Max(0, Mathf.CeilToInt(lo.y - 0.5f));
            int x1 = Mathf.Min(width - 1, Mathf.FloorToInt(hi.x - 0.5f));
            int y1 = Mathf.Min(height - 1, Mathf.FloorToInt(hi.y - 0.5f));
            float winding = Mathf.Sign(Cross(b - a, c - a));

            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    if (winding * Cross(b - a, p - a) < 0f ||
                        winding * Cross(c - b, p - b) < 0f ||
                        winding * Cross(a - c, p - c) < 0f)
                        continue;

                    float r = value;
                    if (fade)
                    {
                        float distance = traveled + Vector2.Distance(entryPoint, p);
                        if (distance >= mossRadius)
                            continue;
                        r *= 1f - distance / mossRadius;
                    }

                    int index = y * width + x;
                    byte encoded = (byte)Mathf.RoundToInt(255f * r);
                    if (encoded > red[index])
                        red[index] = encoded;
                }
            }
                
        }

        // Faces with the same strength can share one shortest-distance search.
        var sources = new Dictionary<float, List<int>>();
        for (int face = 0; face < faceCount; face++)
        {
            float value = strength[face];
            if (!valid[face] || value <= 0f)
                continue;

            Paint(face, value, false, Vector2.zero, 0f);
            if (samplesOnFace[face].Count == 0)
                continue;

            if (!sources.TryGetValue(value, out var faces))
                sources.Add(value, faces = new List<int>());
            faces.Add(face);
        }

        foreach (var group in sources)
        {
            float value = group.Key;
            var best = new Dictionary<int, float>();
            var queue = new SortedSet<(float distance, int id)>();

            void Offer(int id, float distance)
            {
                if (distance >= mossRadius)
                    return;

                if (best.TryGetValue(id, out float old))
                {
                    if (distance >= old)
                        return;
                    queue.Remove((old, id));
                }

                best[id] = distance;
                queue.Add((distance, id));
            }

            foreach (int face in group.Value)
                foreach (var sample in samplesOnFace[face])
                    Offer(sample.id, 0f);

            while (queue.Count > 0)
            {
                var current = queue.Min;
                queue.Remove(current);

                foreach (var use in sampleUses[current.id])
                {
                    // This face already supplies an equal or stronger value
                    // everywhere, including at each of its outgoing edges.
                    if (strength[use.face] >= value)
                        continue;

                    Paint(use.face, value, true, use.point, current.distance);

                    foreach (var next in samplesOnFace[use.face])
                    {
                        float distance = current.distance +
                                        Vector2.Distance(use.point, next.point);
                        Offer(next.id, distance);
                    }
                }
            }
        }

        var texture = new Texture2D(width, height, TextureFormat.R8, false, true);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.LoadRawTextureData(red);
        texture.Apply(false, false);
        return texture;
    }

    float CalculateAO(
        Vector3 position,
        Vector3 normal,
        MeshCollider collider,
        float radius,
        int samples = 64
    )
    {
        normal = normal.normalized;
        int hits = 0;

        Vector3 origin = position + normal * 0.001f;

        for (int i = 0; i < samples; i++)
        {
            Vector3 dir = UnityEngine.Random.onUnitSphere;

            // Restrict direction to the hemisphere
            if (Vector3.Dot(dir, normal) < 0)
                dir = -dir;

            if (collider.Raycast(
                new Ray(origin, dir),
                out RaycastHit hit,
                radius))
            {
                hits++;
            }
        }

        return 1f - (float)hits / samples;
    }
}
