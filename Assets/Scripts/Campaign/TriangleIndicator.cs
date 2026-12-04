using UnityEngine;

public class TriangleIndicator : MonoBehaviour
{
    [SerializeField] private float heightOffset = 20f;
    [SerializeField] private float frequency = 2f;
    private Vector2 targetPosition;
    private RectTransform rectTransform;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        this.rectTransform = this.GetComponent<RectTransform>();    
    }

    // Update is called once per frame
    void Update()
    {
        rectTransform.anchoredPosition = Vector2.Lerp(rectTransform.anchoredPosition, targetPosition + new Vector2(0f, Mathf.Sin(Time.time * frequency) * heightOffset), Time.deltaTime * 10f);
    }



    public void SetPosition(Vector2 position)
    {
        targetPosition = position;
    }
}
