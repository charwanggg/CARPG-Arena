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

    private Color ColorForState(int value)
    {
        return value switch
        {
            0 => emptyColor,
            1 => defaultColor,
            2 => hoveredColor,
            _ => defaultColor
        };
    }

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
        ColorLerp = null;
    }

    public void SetState(int state)
    {
        this.state = state;
        Color newCol = ColorForState(state);

        if (ColorLerp != null)
        {
            StopCoroutine(ColorLerp);
        }

        if (!isActiveAndEnabled)
        {
            material.SetColor("_Color", newCol);
            ColorLerp = null;
            return;
        }

        ColorLerp = StartCoroutine(colorChange(newCol));
    }

    private void OnDisable()
    {
        if (material != null)
            material.SetColor("_Color", ColorForState(state));

        ColorLerp = null;
    }
}
