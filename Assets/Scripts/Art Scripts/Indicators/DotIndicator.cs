using System.Collections;
using UnityEngine;

public class DotIndicator : Indicator
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private Color Blue;
    [SerializeField] private Color Green;
    [SerializeField] private Color Red;
    [SerializeField] private Color White;
    [SerializeField] private Color Orange;
    private bool Locked;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void MoveIndicator(Vector2Int boardPosition)
    {
        if (Locked) return;
        this.transform.position = BattleField.Instance.BoardToWorldSpace(boardPosition);
    }
    
    public void MoveIndicator(Vector3 worldPosition)
    {
        if (Locked) return;
        this.transform.position = worldPosition;
    }   
    public void SetColor(IndicatorColor color)
    {
        Material mat = this.GetComponentInChildren<Renderer>().material;
        switch (color)
        {
            case IndicatorColor.Blue:
                mat.SetColor("_Color", Blue * 1.6f);
                break;
            case IndicatorColor.Green:
                mat.SetColor("_Color", Green * 1.6f);
                break;
            case IndicatorColor.Red:
                mat.SetColor("_Color", Red * 1.6f);
                break;
            case IndicatorColor.White:
                mat.SetColor("_Color", White * 1.6f);
                break;
            case IndicatorColor.Orange:
                mat.SetColor("_Color", Orange * 1.6f); 
                break;
            default: break;
        }
    }

    public void SquareResetRotation()
    {
        if (Locked) return;
        this.transform.eulerAngles = Vector3.zero;
    }
    
    private IEnumerator LockCoroutine()
    {
        Material mat = this.GetComponentInChildren<Renderer>().material;
        SetColor(IndicatorColor.Orange);
        
        float iniVal = 0.6f;
        float dip = 0.3f;
        float duration = 0.2f;
        float t = 0f;
        float value = iniVal;
        while (t < duration)
        {
            float k = t / duration;
            value = Mathf.Lerp(value, iniVal - dip, k);
            mat.SetFloat("_FadeStart", value);
            t += Time.deltaTime;
            yield return null;
        }
        t = 0f;
        while (t < duration)
        {
            float k = t / duration;
            value = Mathf.Lerp(value, iniVal, k);
            mat.SetFloat("_FadeStart", value);
            t += Time.deltaTime;
            yield return null;
        }
    }
    public void LockSquare()
    {
        Locked = true;
        StartCoroutine(LockCoroutine());
    }

    public void UnlockSquare()
    {
        SetColor(IndicatorColor.Blue);
        Locked = false;
    }

    public override void Reset()
    {
        base.Reset();
        UnlockSquare();
    }

}