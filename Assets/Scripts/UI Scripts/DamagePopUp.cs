using TMPro;
using UnityEngine;

public class DamagePopUp : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public AnimationCurve opacityCurve;
    public AnimationCurve scaleCurve;
    public AnimationCurve yCurve;
    public TextMeshProUGUI text;
    public float scaleMult;
    public float yMult;
    private float time;
    private float dur;
    private bool active;
    private Vector2 origin;
    private RectTransform rt;
    void Start()
    {
    }
    public void InitializeDamagePopUp(string damage, float d, Vector2 og)
    {
        //transform.localScale = Vector3.one * scaleMult;
        Vector2 random = new Vector2(Random.Range(-40f, 40f), Random.Range(-40f, 40f));
        rt = this.GetComponent<RectTransform>();
        rt.anchoredPosition = og + random;
        origin = og + random;
        time = 0;
        text.text = damage;
        dur = d;
        active = true;
    }

    // Update is called once per frame
    void Update()
    {
        if (active)
        {
            text.color = new Color(text.color.r, text.color.g, text.color.b, opacityCurve.Evaluate(time / dur));
            rt.localScale = Vector3.one * scaleCurve.Evaluate(time / dur) * scaleMult;
            rt.anchoredPosition = origin + new Vector2(0, yCurve.Evaluate(time / dur) * yMult);
            time += Time.deltaTime;
            if (time > dur)
            {   
                Destroy(this.gameObject);
            }
        }
    }
}
