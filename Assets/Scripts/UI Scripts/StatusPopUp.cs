using System;
using TMPro;
using UnityEngine;

public class StatusPopUp : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI text;
    [SerializeField] private CanvasGroup cg;
    public AnimationCurve opacityCurve;
    public AnimationCurve yCurve;
    public float Duration;
    private bool active;
    private RectTransform rt;
    private Vector2 origin;
    private float time;
    private float deltaUp;
    
    public void Initialize(Actor a, Buff b, PlayerCanvas playerCanvas)
    {
        rt = this.GetComponent<RectTransform>();
        time = 0;
        text.text = b.Name;
        origin = playerCanvas.WorldToCanvasSpace(a.ObjectTransform.position + Vector3.up * 0.5f);
        rt.anchoredPosition = origin;

        cg.alpha = 0;
        active = true;
    }

    void Update()
    {
        if (active)
        {
            cg.alpha = opacityCurve.Evaluate(time / Duration);
            rt.anchoredPosition = origin + new Vector2(0, yCurve.Evaluate(time / Duration)) * 100f;
            time += Time.deltaTime;
            if (time > Duration)
            {
                Destroy(this.gameObject);
            }
        }
    }
}
