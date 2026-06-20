using System.Collections;
using UnityEngine;

public class BlockVFX : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private AnimationCurve movementCurve;
    [SerializeField] private AnimationCurve alphaCurve;
    [SerializeField] private float duration;
    private Material mat;

    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Play()
    {
        StartCoroutine(PlayingVFX());
    }

    private IEnumerator PlayingVFX()
    {
        mat = this.GetComponentInChildren<Renderer>().material;
        float time = 0;

        while (time < duration) {
            float t = time/duration;
            float _t = movementCurve.Evaluate(t) * 0.8f;
            float alpha = alphaCurve.Evaluate(t);
            mat.SetFloat("_t", _t);
            mat.SetFloat("_Alpha", alpha);
            time += Time.deltaTime;
            yield return null;
        }
    }
}
