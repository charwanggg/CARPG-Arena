using UnityEngine;

public class ReactionHitToken : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public bool isPhantom;
    public float speed;
    public Transform container;
    [SerializeField] private CanvasGroup cg;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (isPhantom)
        {
            float t = Mathf.Clamp(Mathf.Sin(Time.time * speed) * 0.8f + 1f, 0f, 1f); // 0 → 1
            cg.alpha = Mathf.Lerp(0.1f, 1f, t);
        }
    }

    public void Insert(GameObject reactionToken)
    {
        if (container.childCount > 0)
        {
            Destroy(container.GetChild(0));
        }
        reactionToken.transform.SetParent(container);
    }
}
