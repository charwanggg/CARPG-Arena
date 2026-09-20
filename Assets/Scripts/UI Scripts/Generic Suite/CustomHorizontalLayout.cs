using System.Collections.Generic;
using UnityEngine;

public class CustomHorizontalLayout : MonoBehaviour
{
    public float spacing = 20f;
    [SerializeField] private TextAnchor childAlignment = TextAnchor.MiddleLeft;

    private RectTransform rt;
    private List<RectTransform> children = new List<RectTransform>();

    public TextAnchor ChildAlignment
    {
        get => childAlignment;
        set
        {
            if (childAlignment == value) return;

            childAlignment = value;
            Rebuild();
        }
    }

    void Awake()
    {
        rt = GetComponent<RectTransform>();
    }
    public void Add(GameObject go)
    {
        if (rt == null)
        {
            rt = GetComponent<RectTransform>();
        }
        RectTransform child = go.GetComponent<RectTransform>();

        child.SetParent(rt, false);

        child.anchorMin = new Vector2(0.5f, 0.5f);
        child.anchorMax = new Vector2(0.5f, 0.5f);
        child.pivot = new Vector2(0.5f, 0.5f);

        // Scale down to fit parent height
        float parentHeight = rt.rect.height - 10;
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

    public void Remove(GameObject go)
    {
        if (go == null) return;

        RectTransform child = go.GetComponent<RectTransform>();
        if (child == null || !children.Remove(child)) return;

        Destroy(go);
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
        if (rt == null)
        {
            rt = GetComponent<RectTransform>();
        }

        float totalWidth = GetTotalWidth();
        float startX;

        switch (childAlignment)
        {
            case TextAnchor.UpperCenter:
            case TextAnchor.MiddleCenter:
            case TextAnchor.LowerCenter:
                startX = -totalWidth / 2f;
                break;

            case TextAnchor.UpperRight:
            case TextAnchor.MiddleRight:
            case TextAnchor.LowerRight:
                startX = rt.rect.width / 2f - 10f - totalWidth;
                break;

            default:
                startX = -rt.rect.width / 2f + 10f;
                break;
        }

        for (int i = 0; i < children.Count; i++)
        {
            RectTransform child = children[i];

            float width = child.rect.width * child.localScale.x;
            float height = child.rect.height * child.localScale.y;
            float x = startX + width / 2f;
            float y;

            switch (childAlignment)
            {
                case TextAnchor.UpperLeft:
                case TextAnchor.UpperCenter:
                case TextAnchor.UpperRight:
                    y = rt.rect.height / 2f - 5f - height / 2f;
                    break;

                case TextAnchor.LowerLeft:
                case TextAnchor.LowerCenter:
                case TextAnchor.LowerRight:
                    y = -rt.rect.height / 2f + 5f + height / 2f;
                    break;

                default:
                    y = 0f;
                    break;
            }

            child.anchoredPosition = new Vector2(x, y);

            startX += width + spacing;
        }
    }

    public void ClearList()
    {
        children.Clear();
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
            total += children[i].rect.width * children[i].localScale.x;
        }

        if (children.Count > 1)
        {
            total += spacing * (children.Count - 1);
        }

        return total;
    }
}
