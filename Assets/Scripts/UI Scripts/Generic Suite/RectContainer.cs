using UnityEngine;

public class RectContainer : MonoBehaviour
{
    public float padding;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private RectTransform parent;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Insert(RectTransform child)
    {
        parent = GetComponent<RectTransform>();
        child.SetParent(parent, false);
        child.anchorMin = new Vector2(0.5f, 0.5f);
        child.anchorMax = new Vector2(0.5f, 0.5f);
        child.pivot = new Vector2(0.5f, 0.5f);
        child.anchoredPosition = Vector2.zero;

        float widthScale = parent.rect.width / (child.rect.width + padding);
        float heightScale = parent.rect.height / (child.rect.height + padding);
        float scale = Mathf.Min(widthScale, heightScale);

        child.localScale = Vector3.one * scale;
    }
}
