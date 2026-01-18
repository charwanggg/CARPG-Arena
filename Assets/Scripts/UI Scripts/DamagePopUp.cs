using TMPro;
using UnityEngine;

public class DamagePopUp : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public AnimationCurve opacityCurve;
    public AnimationCurve scaleCurve;
    public AnimationCurve yCurve;
    public float scaleMult;
    private TextMeshProUGUI text;
    private float time;
    private float dur;
    private bool active;
    private Vector3 origin;
    void Start()
    {
    }
    public void InitializeDamagePopUp(string damage, float d, Vector3 og)
    {
        transform.localScale = Vector3.one * scaleMult;
        Vector3 random = new Vector3(Random.Range(-.5f, .5f), 0, Random.Range(-.5f, .5f));
        this.transform.position = og + random;
        origin = og;
        text = this.gameObject.GetComponent<TextMeshProUGUI>();
        time = 0;
        text.text = damage;
        dur = d;
        active = true;
        this.transform.forward = GameObject.FindGameObjectWithTag("PlayerCamera").transform.forward;
    }

    // Update is called once per frame
    void Update()
    {
        if (active)
        {
            text.color = new Color(1, 1, 1, opacityCurve.Evaluate(time / dur));
            transform.localScale = Vector3.one * scaleCurve.Evaluate(time / dur) * scaleMult;
            transform.position = origin + new Vector3(0, 1 + yCurve.Evaluate(time / dur));
            time += Time.deltaTime;
            if (time > dur)
            {
                Destroy(this.gameObject);
            }
        }
    }
}
