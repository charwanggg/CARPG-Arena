using System;
using UnityEngine;

public class GhostIndicator : Indicator
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public GhostObject GhostObj;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void FaceDirection()
    {
        
    }

    public override void MoveIndicator(Vector2Int boardPosition)
    {
        this.transform.position = BattleField.Instance.BoardToWorldSpace(boardPosition);
    }
    
    public override void MoveIndicator(Vector3 worldPosition)
    {
        this.transform.position = worldPosition;
    }   

}
