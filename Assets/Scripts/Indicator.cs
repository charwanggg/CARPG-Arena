using UnityEngine;

public class Indicator : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private GameObject indObj;
    void Awake()
    {

    }
    void Start()
    {

    }
    // Update is called once per frame
    void Update()
    {

    }

    public void MoveIndicator(Vector2Int boardPosition)
    {
        indObj.transform.position = BattleField.BoardToWorldSpace(boardPosition) + new Vector3(0, 0.9f, 0);
    }
    public void Indicate(Vector3 worldPosition, float scale)
    {
        indObj.transform.position = worldPosition + new Vector3(0, 0.9f, 0);
        indObj.transform.localScale = new Vector3(scale * BattleField.Instance.meter, 1f, scale * BattleField.Instance.meter);
    }

    public void Hide()
    {
        indObj.SetActive(false);
    }

    public void Show()
    {
        indObj.SetActive(true);
    }

    public void Reset()
    {
        indObj.transform.localScale = new Vector3(BattleField.Instance.meter, 1f, BattleField.Instance.meter);
    }
}
