using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class IndicatorManager : MonoBehaviour, IIndicatorService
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

    private T GetIndicator<T>(string id, IndicatorType type) where T : Indicator
    {
        Indicator indicator = GetIndicatorOfType(id, type);
        if (indicator is T typedIndicator)
        {
            return typedIndicator;
        }

        throw new InvalidOperationException(
            $"Indicator '{id}' is a {indicator.GetType().Name}, not the expected {typeof(T).Name}.");
    }

    public void ShowPoint(string id, Vector2Int position)
    {
        DotIndicator indicator = GetIndicator<DotIndicator>(id, IndicatorType.Dot);
        indicator.MoveIndicator(position);
        indicator.Show();
    }

    public void ShowPoint(string id, Vector3 position)
    {
        DotIndicator indicator = GetIndicator<DotIndicator>(id, IndicatorType.Dot);
        indicator.MoveIndicator(position);
        indicator.Show();
    }

    public void ShowTarget(string id, Vector2Int position)
    {
        RingIndicator indicator = GetIndicator<RingIndicator>(id, IndicatorType.Ring);
        indicator.MoveIndicator(position);
        indicator.Show();
    }

    public void SetTargetPressed(string id, bool pressed)
    {
        RingIndicator indicator = GetIndicator<RingIndicator>(id, IndicatorType.Ring);
        if (pressed)
        {
            indicator.Down();
        }
        else
        {
            indicator.Up();
        }
    }

    public void SetTargetFast(string id, bool fast)
    {
        GetIndicator<RingIndicator>(id, IndicatorType.Ring).ToggleFast(fast);
    }

    public void SetTargetColor(string id, IndicatorColor color)
    {
        GetIndicator<RingIndicator>(id, IndicatorType.Ring).SetColor(color);
    }

    public void ShowMovementPath(string id, Movement movement)
    {
        if (movement == null)
        {
            throw new ArgumentNullException(nameof(movement));
        }

        ArrowIndicator indicator = GetIndicator<ArrowIndicator>(id, IndicatorType.Arrow);
        indicator.SetMovement(movement);
        indicator.Show();
    }

    public void ShowPath(string id, IReadOnlyList<Vector2Int> positions)
    {
        if (positions == null)
        {
            throw new ArgumentNullException(nameof(positions));
        }

        ArrowIndicator indicator = GetIndicator<ArrowIndicator>(id, IndicatorType.Arrow);
        indicator.Build(positions.ToList());
        indicator.Show();
    }

    public void ShowRange(string id, IReadOnlyCollection<Vector2Int> spaces)
    {
        if (spaces == null)
        {
            throw new ArgumentNullException(nameof(spaces));
        }

        HexPlaneIndicator indicator = GetIndicator<HexPlaneIndicator>(id, IndicatorType.HexPlane);
        indicator.Reset();
        foreach (Vector2Int space in spaces)
        {
            indicator.AddIndicator(space);
        }
        indicator.Show();
    }

    public void ShowRadius(string id, Vector2Int origin, int radius)
    {
        HexPlaneIndicator indicator = GetIndicator<HexPlaneIndicator>(id, IndicatorType.HexPlane);
        indicator.Reset();
        indicator.IndicateRadius(origin, radius);
        indicator.Show();
    }

    public void ShowArea(
        string id,
        IReadOnlyCollection<Vector2Int> offsets,
        Vector3 worldOrigin)
    {
        if (offsets == null)
        {
            throw new ArgumentNullException(nameof(offsets));
        }

        AOEBuilderIndicator indicator = GetIndicator<AOEBuilderIndicator>(id, IndicatorType.AOEBuilder);
        indicator.Reset();
        indicator.ResetRotation();
        foreach (Vector2Int offset in offsets)
        {
            indicator.AddSpace(offset);
        }
        indicator.BuildIndicator();
        indicator.MoveIndicator(worldOrigin);
        indicator.Show();
    }

    public void ShowAreaRadius(string id, int radius, Vector3 worldOrigin)
    {
        AOEBuilderIndicator indicator = GetIndicator<AOEBuilderIndicator>(id, IndicatorType.AOEBuilder);
        indicator.Reset();
        indicator.ResetRotation();
        indicator.IndicateRadius(Vector2Int.zero, radius);
        indicator.MoveIndicator(worldOrigin);
        indicator.Show();
    }

    public void SetAreaRotation(string id, Vector3 center, float angle)
    {
        AOEBuilderIndicator indicator = GetIndicator<AOEBuilderIndicator>(id, IndicatorType.AOEBuilder);
        indicator.ResetRotation();
        indicator.RotateAround(center, angle);
    }

    public void ResetAreaRotation(string id)
    {
        GetIndicator<AOEBuilderIndicator>(id, IndicatorType.AOEBuilder).ResetRotation();
    }

    public void ShowGhost(string id, Vector2Int position)
    {
        GhostIndicator indicator = GetIndicator<GhostIndicator>(id, IndicatorType.Ghost);
        indicator.MoveIndicator(position);
        indicator.Show();
    }

    public void ShowLink(
        string id,
        Vector2Int start,
        Vector2Int end,
        IndicatorColor color)
    {
        DottedLineIndicator indicator = GetIndicator<DottedLineIndicator>(id, IndicatorType.DottedLine);
        indicator.SetColor(color);
        indicator.BuildStartEnd(start, end);
    }

    public void ShowWorldText(
        string id,
        IWorldTextProvider provider,
        PlayerController controller)
    {
        if (provider == null)
        {
            throw new ArgumentNullException(nameof(provider));
        }
        if (controller == null)
        {
            throw new ArgumentNullException(nameof(controller));
        }

        WorldTextIndicator indicator = GetIndicator<WorldTextIndicator>(id, IndicatorType.WorldText);
        indicator.Initialize(provider, controller);
        indicator.Show();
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
        if (indicators.TryGetValue(name, out Indicator indicator))
        {
            indicator.Reset();
        }
    }

    void IIndicatorService.Reset(string id)
    {
        ResetIndicatorWithName(id);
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

