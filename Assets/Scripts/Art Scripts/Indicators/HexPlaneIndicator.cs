using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HexPlaneIndicator : Indicator
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private GameObject hexPlanePrefab;
    
    private Stack<GameObject> pool;
    private Dictionary<Vector2Int, GameObject> activeIndicators = new Dictionary<Vector2Int, GameObject>();
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void IndicateRadius(Vector2Int origin, int radius)
    {
        List<Vector2Int> positions = BattleField.Instance.GetAreaOfEffect(radius);
        foreach (Vector2Int pos in positions)
        {
            Vector2Int boardPos = origin + pos;
            if (BattleField.Instance.WithinBounds(boardPos))
            {
                AddIndicator(boardPos);
            }
        }
    }

    public void AddIndicator(Vector2Int boardPosition)
    {
        GameObject hexPlane;
        if (pool.Count > 0)
        {
            hexPlane = pool.Pop();
            hexPlane.transform.position = BattleField.Instance.BoardToWorldSpace(boardPosition);
            hexPlane.SetActive(true);
            activeIndicators[boardPosition] = hexPlane;
            return;
        }
        hexPlane = Instantiate(hexPlanePrefab, BattleField.Instance.BoardToWorldSpace(boardPosition), Quaternion.identity, this.transform);
        hexPlane.transform.localScale = Vector3.one * BattleField.Instance.meter;
        activeIndicators[boardPosition] = hexPlane;
    }

    
    public override void Reset()
    {
        if (pool == null) pool = new Stack<GameObject>();

        foreach (var kvp in activeIndicators)
        {
            kvp.Value.SetActive(false);
            pool.Push(kvp.Value);
        }
        activeIndicators.Clear();
    }

}