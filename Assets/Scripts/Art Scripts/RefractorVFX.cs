using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public class RefractorVFX : MonoBehaviour
{
    private int iterations = 8;
    private float maxHeightScale = 1f;
    [SerializeField] private VisualEffect laserPrefab;
    [SerializeField] private List<Transform> laserPositions;
    [SerializeField] private AnimationCurve curve;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Play()
    {
        StartCoroutine(PlayCoroutine());
    }

    private IEnumerator PlayCoroutine()
    {
        float elapsed = 0f;
        float duration = 0.2f;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            elapsed += Time.deltaTime;

            this.transform.localScale = new Vector3(1f, Mathf.Lerp(0f, maxHeightScale, curve.Evaluate(t)), 1f);
            yield return null;
        }

        yield return new WaitForSeconds(0.6f);

        for (int i = 0; i < iterations; i++)
        {
            int r = Random.Range(0, laserPositions.Count);
            VisualEffect laser = Instantiate(laserPrefab, laserPositions[r].position, laserPositions[r].rotation);
            yield return new WaitForSeconds(0.1f);
        }

        elapsed = 0f;
        duration = 0.2f;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            elapsed += Time.deltaTime;

            this.transform.localScale = new Vector3(1f, Mathf.Lerp(maxHeightScale, 0f, curve.Evaluate(t)), 1f);
            yield return null;
        }

        Destroy(this.gameObject);

    }
}
