using System.Collections.Generic;
using UnityEngine;

public class CustomHorizontalLayout : MonoBehaviour
{
    public float spacing = 20f;

    private RectTransform rt;
    private List<RectTransform> children = new List<RectTransform>();

    void Awake()
    {
        rt = GetComponent<RectTransform>();
    }
    public void Add(GameObject go)
    {
        RectTransform child = go.GetComponent<RectTransform>();

        // Set parent
        child.SetParent(rt, false);

        // Ensure center anchors (IMPORTANT)
        child.anchorMin = new Vector2(0.5f, 0.5f);
        child.anchorMax = new Vector2(0.5f, 0.5f);
        child.pivot = new Vector2(0.5f, 0.5f);

        children.Add(child);

        Rebuild();
    }

    public void RemoveAt(int index)
    {
        if (index < 0 || index >= children.Count) return;

        RectTransform child = children[index];

        children.RemoveAt(index);

        if (child != null)
        {
            Destroy(child.gameObject);
        }

        Rebuild();
    }

    public void RemoveLast()
    {
         RectTransform child = children[children.Count - 1];

        children.RemoveAt(children.Count -1);

        if (child != null)
        {
            Destroy(child.gameObject);
        }

        Rebuild();
    }

    void Rebuild()
    {
        // Start from LEFT edge of parent
        float startX = -rt.rect.width / 2f;

        for (int i = 0; i < children.Count; i++)
        {
            RectTransform child = children[i];

            float width = child.rect.width;
            // Position is center of element
            float x = startX + width / 2f;
            //float parentCenterY = (0.5f - rt.pivot.y) * rt.rect.height;

            child.anchoredPosition = new Vector2(x, 10f);

            // Move cursor forward
            startX += width + spacing;
        }
    }

    float GetTotalWidth()
    {
        float total = 0f;

        for (int i = 0; i < children.Count; i++)
        {
            total += children[i].rect.width;
        }

        if (children.Count > 1)
        {
            total += spacing * (children.Count - 1);
        }

        return total;
    }
}