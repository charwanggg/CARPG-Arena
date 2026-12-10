using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MapSelector : MonoBehaviour
{
    [SerializeField] private List<MapInfo> maps = new();
    [SerializeField] private Image sprite;
    [SerializeField] private TextMeshProUGUI mapName;
    private int currentIndex;

    private void Start() => UpdateDisplay();

    public MapInfo GetSelectedMap() => maps.Count == 0 ? default : maps[currentIndex];

    public void UpdateDisplay()
    {
        MapInfo selectedMap = GetSelectedMap();
        sprite.sprite = selectedMap.MapSprite;
        sprite.enabled = selectedMap.MapSprite != null;
        mapName.text = selectedMap.MapName ?? string.Empty;
    }

    public void Move(int num)
    {
        int mapCount = maps.Count;
        if (mapCount == 0)
            return;

        currentIndex = (int)(((long)currentIndex + num) % mapCount);
        if (currentIndex < 0)
            currentIndex += mapCount;

        UpdateDisplay();
    }
}


[System.Serializable]
public struct MapInfo
{
    public Sprite MapSprite;
    public string MapName;
}
