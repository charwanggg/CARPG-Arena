using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MapSelector : MonoBehaviour
{
    [SerializeField] private List<MapInfo> maps = new();
    [SerializeField] private Image sprite;
    [SerializeField] private TextMeshProUGUI mapName;

    [Header("Transition")]
    [SerializeField] private float transitionDuration;
    [SerializeField] private AnimationCurve transitionCurve;
    [SerializeField] private Color fadeIntocolor;
    [SerializeField] private Vector3 targetIniScale;
    [SerializeField] private Vector3 targetFinalScale;
    private int currentIndex;
    private Coroutine transitionCor;

    private void Start() => UpdateDisplay(false);

    public MapInfo GetSelectedMap() => maps.Count == 0 ? default : maps[currentIndex];

    public void UpdateDisplay(bool transition = true)
    {
        MapInfo selectedMap = GetSelectedMap();
        sprite.sprite = selectedMap.MapSprite;
        sprite.enabled = selectedMap.MapSprite != null;
        mapName.text = selectedMap.MapName ?? string.Empty; 

        if (!transition) return;
        if (transitionCor != null)
        {
            StopCoroutine(transitionCor);
        }
        transitionCor = StartCoroutine(SelectMapCoroutine());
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

    private IEnumerator SelectMapCoroutine() {
        float elapsed = 0f;
        float duration = transitionDuration;
        while (elapsed < duration)
        {
            float t = transitionCurve.Evaluate(elapsed/duration);
            sprite.color = Color.Lerp(fadeIntocolor, Color.white, t);
            sprite.transform.localScale = Vector3.Lerp(targetIniScale, targetFinalScale, t);
            yield return null;
            elapsed += Time.deltaTime;
        }

        sprite.color = Color.white;
        sprite.transform.localScale = targetFinalScale;
        transitionCor = null;

    }
}


[System.Serializable]
public struct MapInfo
{
    public Sprite MapSprite;
    public string MapName;
}
