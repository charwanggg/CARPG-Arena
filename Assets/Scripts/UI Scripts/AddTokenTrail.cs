using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AddTokenTrail : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    RectTransform rt;
    Vector2 start;
    Vector2 end;
    GameObject token;
    Vector2 control;
    float duration = 0.5f;
    float time;
    private float arcHeight = 100f; // bigger because UI units are pixels
    public bool Arrived;
    [SerializeField] private GameObject AddPopRing;

    void Awake()
    {
        rt = GetComponent<RectTransform>();
    }

    public void Init(Vector2 s, Vector2 e, GameObject g)
    {
        start = s;
        end = e;
        token = g;

        arcHeight = Random.Range(200f, 400f);

        Vector2 mid = (start + end) * 0.5f;

        // IMPORTANT: use UI "up" direction (Vector2.up)

        Vector2 dir = s - e;
        Vector2 perp = new Vector2(-dir.y, dir.x).normalized;
        if (perp.y < 0)
        {
            perp *= -1;
        }
        
        control = mid + perp * arcHeight;

        // set initial position
        rt.anchoredPosition = start;
        BuildCurve();
    }

    List<float> cumulativeLengths = new List<float>();
    List<Vector2> samples = new List<Vector2>();

    float totalLength;

    void BuildCurve()
    {
        samples.Clear();
        cumulativeLengths.Clear();

        int resolution = 10;

        Vector2 prev = start;
        float length = 0f;

        samples.Add(prev);
        cumulativeLengths.Add(0f);

        for (int i = 1; i <= resolution; i++)
        {
            float t = i / (float)resolution;
            Vector2 p = QuadraticBezier(start, control, end, t);

            length += Vector2.Distance(prev, p);

            samples.Add(p);
            cumulativeLengths.Add(length);

            prev = p;
        }

        totalLength = length;
    }

    public float speed = 1000f; // UI units per second

    float distanceTravelled = 0f;

    void Update()
    {
        if (!Arrived)
        {
            distanceTravelled += speed * Time.deltaTime;

            float targetDist = Mathf.Min(distanceTravelled, totalLength);

            float t = GetTFromDistance(targetDist);

            rt.anchoredPosition = QuadraticBezier(start, control, end, t);

            if (distanceTravelled >= totalLength && !Arrived)
            {
                OnArrive();
            }
        }
    }

    float GetTFromDistance(float dist)
    {
        for (int i = 1; i < cumulativeLengths.Count; i++)
        {
            if (cumulativeLengths[i] >= dist)
            {
                float prevDist = cumulativeLengths[i - 1];
                float nextDist = cumulativeLengths[i];

                float segmentT = (dist - prevDist) / (nextDist - prevDist);

                float t0 = (i - 1) / (float)(cumulativeLengths.Count - 1);
                float t1 = i / (float)(cumulativeLengths.Count - 1);

                return Mathf.Lerp(t0, t1, segmentT);
            }
        }
        return 1f;
    }
    Vector2 QuadraticBezier(Vector2 a, Vector2 b, Vector2 c, float t)
    {
        return Mathf.Pow(1 - t, 2) * a +
               2 * (1 - t) * t * b +
               Mathf.Pow(t, 2) * c;
    }

    public void Stop()
    {
        Arrived = true;
        StartCoroutine(DestroyCoroutine());
    }

    void OnArrive()
    {
        Arrived = true;
        if (token != null)
        {
            Instantiate(AddPopRing, token.transform);
            token.SetActive(true);
        }
        StartCoroutine(DestroyCoroutine());
    }
    
    private IEnumerator DestroyCoroutine()
    {
        yield return new WaitForSeconds(0.3f);
        Destroy(this.gameObject);
    }
}
