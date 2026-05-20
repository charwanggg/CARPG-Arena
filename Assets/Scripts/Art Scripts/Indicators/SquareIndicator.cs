using System.Collections;
using UnityEngine;

public class SquareIndicator : Indicator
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

    public void IndicateRange(Vector2Int BoardPosition, int range) {
        
    }

    public void MoveSquareIndicator(Vector2Int boardPosition)
    {
        if (Locked) return;
        this.transform.position = BattleField.Instance.BoardToWorldSpace(boardPosition);
    }
    public void IndicateSquare(Vector3 worldPosition, float scale)
    {
        if (Locked) return;
        this.transform.position = worldPosition;
        this.transform.localScale = new Vector3(scale * BattleField.Instance.meter, 1f, scale * BattleField.Instance.meter);
    }

    public void IndicateSquare(Vector3 worldPosition, Vector3 scale)
    {
        if (Locked) return;
        this.transform.position = worldPosition;
        this.transform.localScale = new Vector3(scale.x * BattleField.Instance.meter, 1f, scale.z * BattleField.Instance.meter);
    }
    public void MoveSquare(Vector3 pos)
    {
        if (Locked) return;
        this.transform.position = pos;
        Debug.Log("AFTER MOVE: " + this.transform.position);
    }
    public void RotateSquare(Quaternion q)
    {
        this.transform.rotation = q;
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

    public void SquareRotateAround(Vector3 center, float angle)
    {
        if (Locked) return;
        this.transform.RotateAround(center, Vector3.up, angle);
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

public enum IndicatorColor {
    Blue, Green, Red, White, Orange
}