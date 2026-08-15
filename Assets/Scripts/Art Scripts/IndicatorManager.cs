using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class IndicatorManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private GameObject hexIndicatorPrefab;
    [SerializeField] private GameObject lineIndicatorPrefab;
    [SerializeField] private GameObject cylinderIndicatorPrefab;
    [SerializeField] private GameObject dotIndicatorPrefab;
    [SerializeField] private GameObject hexPlaneIndicatorPrefab;
    [SerializeField] private GameObject aoeBuilderIndicatorPrefab;
    [SerializeField] private GameObject ringIndicatorPrefab;
    [SerializeField] private GameObject ghostIndicatorPrefab;
    [SerializeField] private GameObject dottedLineIndicatorPrefab;
    [SerializeField] private GameObject arrowIndicatorPrefab;
    [SerializeField] private GameObject worldTextIndicatorPrefab;
    public Dictionary<string, Indicator> indicators = new Dictionary<string, Indicator>();
    private LinkedList<Indicator> indicatorPool = new LinkedList<Indicator>();
    public void AddIndicator(IndicatorType indType, string name)
    {
        GameObject g = TryGetIndicatorFromPool(indType);
        if (g != null)
        {
            indicators.Add(name, g.GetComponent<Indicator>());
        }
    }

    private GameObject TryGetIndicatorFromPool(IndicatorType indType)
    {
        GameObject prefab = indType switch
        {
            IndicatorType.Hex => hexIndicatorPrefab,
            IndicatorType.Line => lineIndicatorPrefab,
            IndicatorType.Cylinder => cylinderIndicatorPrefab,
            IndicatorType.Dot => dotIndicatorPrefab,
            IndicatorType.HexPlane => hexPlaneIndicatorPrefab,
            IndicatorType.AOEBuilder => aoeBuilderIndicatorPrefab,
            IndicatorType.Ring => ringIndicatorPrefab,
            IndicatorType.Ghost => ghostIndicatorPrefab,
            IndicatorType.DottedLine => dottedLineIndicatorPrefab,
            IndicatorType.Arrow => arrowIndicatorPrefab,
            IndicatorType.WorldText => worldTextIndicatorPrefab,
            _ => null
        };

        if (prefab == null)
            return null;

        System.Type targetType = prefab.GetComponent<Indicator>().GetType();

        Indicator found = indicatorPool.FirstOrDefault(ind =>
            targetType.IsAssignableFrom(ind.GetType()));

        if (found != null)
        {
            indicatorPool.Remove(found);
            return found.gameObject;
        }

        return Instantiate(prefab, transform);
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
   
    public void ResetManager()
    {
        foreach (var ind in indicators)
        {
            ind.Value.Reset();
            indicatorPool.AddLast(ind.Value);
        }
        indicators.Clear();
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
    HexPlane,
    AOEBuilder,
    Ring,
    Ghost,
    DottedLine,
    Arrow,
    WorldText,
}

