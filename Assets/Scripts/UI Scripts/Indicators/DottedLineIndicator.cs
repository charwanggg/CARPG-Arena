using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DottedLineIndicator : Indicator
{
    [SerializeField] private Material blue;
    [SerializeField] private Material red;
    [SerializeField] private GameObject segmentPrefab;
    [SerializeField] private float distance = 1f;
    [SerializeField] private float flowSpeed = 1f;
    [SerializeField] private int segmentsBuiltPerFrame = 8;
    [SerializeField] private float verticalOffset = 0.3f;

    private readonly List<GameObject> activeSegments = new List<GameObject>();
    private readonly Stack<GameObject> segmentPool = new Stack<GameObject>();
    private readonly Dictionary<GameObject, Vector3> originalScales = new Dictionary<GameObject, Vector3>();

    private Coroutine buildCoroutine;
    private Vector3 lineStart;
    private Vector3 lineDirection;
    private float lineLength;
    private float phase;
    private bool isBuilt;
    private Material currentMaterial;

    // Update is called once per frame
    void Update()
    {
        if (!isBuilt) return;

        phase += flowSpeed * Time.deltaTime;
        phase = Mathf.Repeat(phase, SegmentDistance);
        PositionSegments();
    }

    public void BuildStartEnd(Vector3 start, Vector3 end) 
    {
        if (buildCoroutine != null)
        {
            StopCoroutine(buildCoroutine);
        }

        Show();
        buildCoroutine = StartCoroutine(BuildStartEndCoroutine(start, end));
    }

    public void BuildStartEnd(Vector2Int boardStart, Vector2Int boardEnd)
    {
        Vector3 worldStart = BattleField.Instance.BoardToWorldSpace(boardStart);
        Vector3 worldEnd = BattleField.Instance.BoardToWorldSpace(boardEnd);
        Vector3 dir = worldEnd - worldStart;
        dir.Normalize();

        worldStart += dir * 0.866025f * BattleField.Instance.meter;
        worldEnd -= dir * 0.866025f * BattleField.Instance.meter;

        BuildStartEnd(worldStart, worldEnd);
    }

    public override void Hide()
    {
        if (buildCoroutine != null)
        {
            StopCoroutine(buildCoroutine);
            buildCoroutine = null;
        }

        ReturnActiveSegmentsToPool();
        base.Hide();
    }

    public override void Reset()
    {
        if (buildCoroutine != null)
        {
            StopCoroutine(buildCoroutine);
            buildCoroutine = null;
        }

        ReturnActiveSegmentsToPool();
        lineStart = Vector3.zero;
        lineDirection = Vector3.forward;
        lineLength = 0f;
        phase = 0f;
    }

    private IEnumerator BuildStartEndCoroutine(Vector3 start, Vector3 end)
    {
        ReturnActiveSegmentsToPool();

        lineStart = start;
        Vector3 line = end - start;
        lineLength = line.magnitude;
        phase = 0f;

        if (segmentPrefab == null || lineLength <= BattleField.Instance.meter)
        {
            buildCoroutine = null;
            yield break;
        }

        lineDirection = line / lineLength;
        int segmentCount = Mathf.CeilToInt((lineLength + DefaultSegmentLength) / SegmentDistance) + 1;
        int perFrame = Mathf.Max(1, segmentsBuiltPerFrame);

        for (int i = 0; i < segmentCount; i++)
        {
            activeSegments.Add(GetSegmentFromPool());

            if ((i + 1) % perFrame == 0)
            {
                yield return null;
            }
        }

        isBuilt = true;
        PositionSegments();
        buildCoroutine = null;
    }

    private GameObject GetSegmentFromPool()
    {
        GameObject segment = segmentPool.Count > 0
            ? segmentPool.Pop()
            : Instantiate(segmentPrefab, transform);

        if (!originalScales.ContainsKey(segment))
        {
            originalScales.Add(segment, segment.transform.localScale);
        }

        ApplyMaterial(segment);
        segment.SetActive(true);
        return segment;
    }

    private void ReturnActiveSegmentsToPool()
    {
        isBuilt = false;

        foreach (GameObject segment in activeSegments)
        {
            if (segment == null) continue;

            if (originalScales.TryGetValue(segment, out Vector3 originalScale))
            {
                segment.transform.localScale = originalScale;
            }

            segment.SetActive(false);
            segmentPool.Push(segment);
        }

        activeSegments.Clear();
    }

    private void PositionSegments()
    {
        for (int i = 0; i < activeSegments.Count; i++)
        {
            float segmentEnd = phase + i * SegmentDistance;
            float segmentStart = segmentEnd - GetSegmentLength(activeSegments[i]);
            float visibleStart = Mathf.Max(0f, segmentStart);
            float visibleEnd = Mathf.Min(lineLength, segmentEnd);
            float visibleLength = visibleEnd - visibleStart;

            GameObject segment = activeSegments[i];
            if (visibleLength <= Mathf.Epsilon)
            {
                segment.SetActive(false);
                continue;
            }

            segment.SetActive(true);

            Vector3 originalScale = originalScales[segment];
            Vector3 midpoint = lineStart + lineDirection * (visibleStart + visibleLength * 0.5f) + Vector3.up * verticalOffset;

            segment.transform.position = midpoint;
            segment.transform.rotation = Quaternion.LookRotation(lineDirection, Vector3.up);
            segment.transform.localScale = new Vector3(originalScale.x, originalScale.y, visibleLength);
        }
    }

    public void SetColor(IndicatorColor color)
    {
        currentMaterial = color switch
        {
            IndicatorColor.Blue => blue,
            IndicatorColor.Red => red,
            _ => currentMaterial
        };

        foreach (GameObject segment in activeSegments)
        {
            ApplyMaterial(segment);
        }

        foreach (GameObject segment in segmentPool)
        {
            ApplyMaterial(segment);
        }
    }

    private void ApplyMaterial(GameObject segment)
    {
        if (segment == null || currentMaterial == null) return;

        Renderer rend = segment.GetComponentInChildren<Renderer>();
        if (rend == null) return;

        Material[] materials = rend.materials;
        if (materials.Length == 0) return;

        materials[0] = currentMaterial;
        rend.materials = materials;
    }

    private float SegmentDistance
    {
        get { return Mathf.Max(0.01f, distance); }
    }

    private float DefaultSegmentLength
    {
        get { return segmentPrefab == null ? 0.01f : Mathf.Max(0.01f, segmentPrefab.transform.localScale.z); }
    }

    private float GetSegmentLength(GameObject segment)
    {
        return Mathf.Max(0.01f, originalScales[segment].z);
    }
}
