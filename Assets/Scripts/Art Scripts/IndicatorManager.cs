using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IndicatorManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private GameObject hexIndicatorPrefab;
    [SerializeField] private GameObject lineIndicatorPrefab;
    [SerializeField] private GameObject cylinderIndicatorPrefab;
    [SerializeField] private GameObject dotIndicatorPrefab;
    public Dictionary<string, Indicator> indicators = new Dictionary<string, Indicator>();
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

    public void AddIndicator(IndicatorType indType, string name)
    {
        switch (indType)
        {
            case IndicatorType.Hex:
                GameObject g = TryGetIndicatorFromPool(indType);
                indicators.Add(name, g.GetComponent<Indicator>());
                break;
            case IndicatorType.Line:
                g = TryGetIndicatorFromPool(indType);
                indicators.Add(name, g.GetComponent<Indicator>());
                break;
            case IndicatorType.Cylinder:
                g = TryGetIndicatorFromPool(indType);
                indicators.Add(name, g.GetComponent<Indicator>());
                break;
            case IndicatorType.Dot:
                g = TryGetIndicatorFromPool(indType);
                indicators.Add(name, g.GetComponent<Indicator>());
                break;
            default: break;
        }
    }

    private GameObject TryGetIndicatorFromPool(IndicatorType indType)
    {
        foreach (Indicator ind in indicatorPool)
        {
            switch (indType)
            {
                case IndicatorType.Hex:
                    if (ind is SquareIndicator)
                    {
                        indicatorPool.Remove(ind);
                        return ind.gameObject;
                    }
                    break;
                case IndicatorType.Line:
                    if (ind is LineIndicator)
                    {
                        indicatorPool.Remove(ind);
                        return ind.gameObject;
                    }
                    break;
                case IndicatorType.Cylinder:
                    if (ind is CylinderIndicator)
                    {
                        indicatorPool.Remove(ind);
                        return ind.gameObject;
                    }
                    break;
                case IndicatorType.Dot:
                    if (ind is DotIndicator) {
                        indicatorPool.Remove(ind);
                        return ind.gameObject;
                    }
                    break;
                default: break;
            }
        }
    
        switch (indType)
        {
            case IndicatorType.Hex:
                return Instantiate(hexIndicatorPrefab, transform);
            case IndicatorType.Line:
                return Instantiate(lineIndicatorPrefab, transform);
            case IndicatorType.Cylinder:
                return Instantiate(cylinderIndicatorPrefab, transform);
            case IndicatorType.Dot:
                return Instantiate(dotIndicatorPrefab, transform);
            default: return null;
        }
    }
    public void Hide(string name)
    {
        if (indicators.ContainsKey(name))
        {
            indicators[name].Hide();
        }
    }

    public void HideAll()
    {
        foreach (var ind in indicators)
        {
            ind.Value.Hide();
        }
    }

    public void Show(string name)
    {
        if (indicators.ContainsKey(name))
        {
            indicators[name].Show();
        }
    }

    public void ShowAll()
    {
        foreach (var ind in indicators)
        {
            ind.Value.Show();
        }
    }
    public void ResetIndicatorWithName(string name)
    {
        if (indicators.ContainsKey(name))
        {
            indicators[name].Reset();
        }
    }
    private LinkedList<Indicator> indicatorPool = new LinkedList<Indicator>();
    public void ResetManager()
    {
        foreach (var ind in indicators)
        {
            ind.Value.Reset();
            indicatorPool.AddLast(ind.Value);
        }
        indicators.Clear();
    }

    public Indicator GetIndicatorOfType(string name, IndicatorType indType)
    {
        if (indicators.ContainsKey(name))
        {
            return indicators[name];
        }
        else
        {
            AddIndicator(indType, name);
            return indicators[name];
        }
    }


    public void ResetAll()
    {
        foreach (var ind in indicators)
        {
            ind.Value.Reset();
        }
    }
}

public enum IndicatorType
{
    Hex,
    Line,
    Cylinder,
    Dot, 
}