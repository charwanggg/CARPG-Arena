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

        child.SetParent(rt, false);

        child.anchorMin = new Vector2(0.5f, 0.5f);
        child.anchorMax = new Vector2(0.5f, 0.5f);
        child.pivot = new Vector2(0.5f, 0.5f);

        // Scale down to fit parent height
        float parentHeight = rt.rect.height - 10;
        Debug.Log("Parent Height: " + parentHeight);
        float childHeight = child.rect.height;


        if (childHeight > parentHeight && childHeight > 0f)
        {
            float scale = parentHeight / childHeight;
            child.localScale = Vector3.one * scale;
        }
        else
        {
            child.localScale = Vector3.one;
        }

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
        float startX = -rt.rect.width / 2f + 10f;

        for (int i = 0; i < children.Count; i++)
        {
            RectTransform child = children[i];

            float width = child.rect.width * child.localScale.x;
            // Position is center of element
            float x = startX + width / 2f;
            //float parentCenterY = (0.5f - rt.pivot.y) * rt.rect.height;

            child.anchoredPosition = new Vector2(x, 0f);

            // Move cursor forward
            startX += width + spacing;
        }
    }

    public void Clear()
    {
        List<GameObject> childrenToDestroy = new List<GameObject>();

        foreach (Transform child in this.transform)
        {
            childrenToDestroy.Add(child.gameObject);
        }
        foreach (GameObject child in childrenToDestroy)
        {
            Destroy(child);
        }

        children.Clear();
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