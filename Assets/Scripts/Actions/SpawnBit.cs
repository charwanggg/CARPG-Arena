using System;
using System.Collections;
using UnityEngine;
using UnityEngine.VFX;

public class SpawnBit : IActionBit
{
    private IBoardEntity actingEntity;
    private GameObject spawnPrefab;
    public Vector2Int Location { get; private set; }
    public Vector2Int Range { get; set; }
    public SpawnBit(IBoardEntity spawner, GameObject spawnPre, Vector2Int loc)
    {
        actingEntity = spawner;
        spawnPrefab = spawnPre;
        Location = loc;
    }

    public void Resolve(out string info)
    {
        IBoardEntity onSpace = BattleField.Instance.SpaceAt(Location).onThisSpace;
        if (onSpace == null && BattleField.InRange(Range, actingEntity.BoardPosition, Location))
        {
            GameObject g = SpawnManager.Instance.InstantiatePrefab(spawnPrefab);
            
            g.GetComponent<IBoardEntity>().Spawn(Location);
            info = "success";
            return;
        } 
        info = "fail";
    }   
}
