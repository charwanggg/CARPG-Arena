using System.Collections.Generic;
using UnityEngine;

public class LineIndicator : Indicator
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    
    [SerializeField] private LineRenderer lineIndicator;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void SetLineRenderer(Movement m)
    {
        List<Vector3> positions = new List<Vector3>();
        List<Vector2Int> boardPos = m.path;
        foreach (Vector2Int v2 in boardPos)
        {
            positions.Add(BattleField.Instance.BoardToWorldSpace(v2) + Vector3.up * 0.7f);
        }
        lineIndicator.positionCount = positions.Count;
        lineIndicator.SetPositions(positions.ToArray());
    }    
    
}
