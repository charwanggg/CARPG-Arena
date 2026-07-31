using TMPro;
using UnityEngine;

public class DamagePopUp : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public AnimationCurve opacityCurve;
    public AnimationCurve scaleCurve;
    public AnimationCurve yCurve;
    public TextMeshProUGUI RedText;
    public TextMeshProUGUI BlueText;
    public TextMeshProUGUI GreenText;
    public float scaleMult;
    public float yMult;
    private float time;
    private float duration;
    private bool active;
    private Vector2 origin;
    private RectTransform rt;
    TextMeshProUGUI selectedText;
    void Start()
    {
    }
    public void InitializeDamagePopUp(string damage, float dur, Vector2 og, int actualDamage = -1, DamageNumberColor color = DamageNumberColor.Red)
    {
        if (actualDamage != -1)
        {
            scaleMult = 0.75f + Mathf.Clamp01(Mathf.InverseLerp(10, 50, actualDamage));
        }

        switch (color)
        {
            case DamageNumberColor.Red: selectedText = RedText; break;
            case DamageNumberColor.Blue: selectedText = BlueText; break;
            case DamageNumberColor.Green: selectedText = GreenText; break;
            default: selectedText = RedText; break;
        }

        selectedText.gameObject.SetActive(true);

        transform.localScale = Vector3.one * scaleMult;
        Vector2 random = new Vector2(Random.Range(-40f, 40f), Random.Range(-40f, 40f));
        rt = this.GetComponent<RectTransform>();
        rt.anchoredPosition = og + random;
        origin = og + random;
        time = 0;
        selectedText.text = damage;
        duration = dur;
        active = true;
    }

    // Update is called once per frame
    void Update()
    {
        if (active)
        {
            selectedText.color = new Color(selectedText.color.r, selectedText.color.g, selectedText.color.b, opacityCurve.Evaluate(time / duration));
            rt.localScale = Vector3.one * scaleCurve.Evaluate(time / duration) * scaleMult;
            rt.anchoredPosition = origin + new Vector2(0, yCurve.Evaluate(time / duration) * yMult);
            time += Time.unscaledDeltaTime;
            if (time > duration)
            {   
                Destroy(this.gameObject);
            }
        }
    }
}

public enum DamageNumberColor
{
    Red,
    Blue, 
    Green,
}
