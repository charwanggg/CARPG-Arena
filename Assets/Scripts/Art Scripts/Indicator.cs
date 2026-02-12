using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Indicator : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private GameObject squareIndicator;
    [SerializeField] private Color baseColor;
    [SerializeField] private Color lockedColor;

    [SerializeField] private LineRenderer lineIndicator;
    void Awake()
    {

    }
    void Start()
    {

    }
    // Update is called once per frame
    void Update()
    {

    }

    public void MoveSquareIndicator(Vector2Int boardPosition)
    {
        if (Locked) return;
        squareIndicator.transform.position = BattleField.BoardToWorldSpace(boardPosition);
    }
    public void IndicateSquare(Vector3 worldPosition, float scale)
    {
        if (Locked) return;
        squareIndicator.transform.position = worldPosition;
        squareIndicator.transform.localScale = new Vector3(scale * BattleField.Instance.meter, 1f, scale * BattleField.Instance.meter);
    }

    public void IndicateSquare(Vector3 worldPosition, Vector3 scale)
    {
        if (Locked) return;
        squareIndicator.transform.position = worldPosition;
        squareIndicator.transform.localScale = new Vector3(scale.x * BattleField.Instance.meter, 1f, scale.z * BattleField.Instance.meter);
    }
    public void MoveSquare(Vector3 pos)
    {
        if (Locked) return;
        squareIndicator.transform.position = pos;
    }
    public void SquareRotateAround(Vector3 center, float angle)
    {
        if (Locked) return;
        squareIndicator.transform.RotateAround(center, Vector3.up, angle);
    }
    public void SquareResetRotation()
    {
        if (Locked) return;
        squareIndicator.transform.eulerAngles = Vector3.zero;
    }
    
    private bool Locked;
    public void LockSquare()
    {
        Locked = true;
        StartCoroutine(LockCoroutine());
    }

    private IEnumerator LockCoroutine()
    {
        Material mat = squareIndicator.GetComponentInChildren<Renderer>().material;
        mat.SetColor("_Color", lockedColor);
        
        float iniVal = 0.6f;
        float dip = 0.3f;
        float elapsed = 0f;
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

    public void UnlockSquare()
    {
        Material mat = squareIndicator.GetComponentInChildren<Renderer>().material;
        mat.SetColor("_Color", baseColor);
        Locked = false;
    }

    public Vector3 GetPosition()
    {
        return squareIndicator.transform.position;
    }
    public void RotateSquare(Quaternion q)
    {
        squareIndicator.transform.rotation = q;
    }
    public void SetLineRenderer(Movement m)
    {
        List<Vector3> positions = new List<Vector3>();
        List<Vector2Int> boardPos = m.path;
        foreach (Vector2Int v2 in boardPos)
        {
            positions.Add(BattleField.BoardToWorldSpace(v2) + Vector3.up * 0.7f);
        }
        lineIndicator.positionCount = positions.Count;
        lineIndicator.SetPositions(positions.ToArray());
    }    

    public void Hide(IndicatorType it)
    {
        switch (it)
        {
            case IndicatorType.Square: squareIndicator.SetActive(false); break;
            case IndicatorType.Line: lineIndicator.gameObject.SetActive(false); break;
            default: HideAll(); break;
        }
    }

    public void HideAll()
    {
        squareIndicator.SetActive(false);
        lineIndicator.gameObject.SetActive(false);
    }

    public void Show(IndicatorType it)
    {
        switch (it)
        {
            case IndicatorType.Square: squareIndicator.SetActive(true); break;
            case IndicatorType.Line: lineIndicator.gameObject.SetActive(true); break;
            default: break;
        }
    }

    public void ShowAll()
    {
        squareIndicator.SetActive(true);
        lineIndicator.gameObject.SetActive(true);
    }
    public void Reset(IndicatorType it)
    {
        switch (it)
        {
            case IndicatorType.Square: squareIndicator.transform.localScale = new Vector3(BattleField.Instance.meter, 1f, BattleField.Instance.meter); break;
            case IndicatorType.Line: lineIndicator.positionCount = 0; break;
            default: ResetAll(); break;
        }
    }

    public void ResetAll()
    {
        squareIndicator.transform.localScale = new Vector3(BattleField.Instance.meter, 1f, BattleField.Instance.meter);
        lineIndicator.positionCount = 0; 
    }
}

public enum IndicatorType
{
    Square,
    Line,
}