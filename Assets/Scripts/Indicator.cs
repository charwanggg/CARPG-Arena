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

    public void MoveIndicator(Vector3 worldPosition)
    {
        indObj.transform.position = worldPosition + new Vector3(0, 0.9f, 0);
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
        
    }
}
