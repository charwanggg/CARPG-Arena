using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ActionCounter : MonoBehaviour
{
    [SerializeField] private Image image;
    [SerializeField, ColorUsage(true, true)] private Color defaultColor;
    [SerializeField, ColorUsage(true, true)] private Color hoveredColor;
    [SerializeField, ColorUsage(true, true)] private Color emptyColor;
    int state;
    private Material material;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        material = new Material(image.material);
        image.material = material;
    }
    // Update is called once per frame
    void Update()
    {

    }

    private Coroutine ColorLerp;

    private IEnumerator colorChange(Color end)
    {
        Color start = material.GetColor("_Color");
        float elapsed = 0f;
        float duration = 0.1f;
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            material.SetColor("_Color", Color.Lerp(start, end, t));
            elapsed += Time.deltaTime;
            yield return null;
        }

        material.SetColor("_Color", end);
    }

    public void SetState(int state)
    {
        Color newCol = state switch
        {
            0 => emptyColor,
            1 => defaultColor,
            2 => hoveredColor,
            _ => defaultColor
        };

        if (ColorLerp != null)
        {
            StopCoroutine(ColorLerp);
        }
        ColorLerp = StartCoroutine(colorChange(newCol));
    }
}
