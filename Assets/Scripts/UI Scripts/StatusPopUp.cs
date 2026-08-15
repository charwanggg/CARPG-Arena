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
    private PlayerCanvas playerCanvas;
    [SerializeField] private float yScale = 100f;
    private void BaseInit()
    {
        rt = this.GetComponent<RectTransform>();
        time = 0;        
        rt.anchoredPosition = origin;
        cg.alpha = 0;
        active = true;
    }
    public void InitializeActionCountChange(Actor a, int change, PlayerCanvas pCanvas)
    {
        playerCanvas = pCanvas;
        origin = playerCanvas.WorldToCanvasSpace(a.ObjectTransform.position + Vector3.up * 3f);

        BaseInit();
        text.text = change > 0 ? "+" + change : "" + change;
    }
    public void InitializeBuff(Actor a, Buff b, PlayerCanvas pCanvas)
    {
        playerCanvas = pCanvas;
        origin = playerCanvas.WorldToCanvasSpace(a.ObjectTransform.position + Vector3.up * 0.5f);

        BaseInit();        
        text.text = b.Name;        
    }
    
    public void InitializeBuff(Actor a, string s, PlayerCanvas pCanvas)
    {
        playerCanvas = pCanvas;
        origin = playerCanvas.WorldToCanvasSpace(a.ObjectTransform.position + Vector3.up * 0.5f);

        BaseInit();        
        text.text = s;   
    }



    void Update()
    {
        if (active)
        {
            cg.alpha = opacityCurve.Evaluate(time / Duration);
            rt.anchoredPosition = origin + new Vector2(0, yCurve.Evaluate(time / Duration)) * yScale;
            time += Time.unscaledDeltaTime;
            if (time > Duration)
            {
                Destroy(this.gameObject);
            }
        }
    }
}
