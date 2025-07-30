using UnityEngine;

public class Indicator : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private static Indicator instance;
    public static Indicator Instance { get => instance; }

    [SerializeField] private GameObject indObj;
    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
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
        indObj.transform.position = BattleField.BoardToWorldSpace(boardPosition) + new Vector3(0, 1, 0);
    }

    public void MoveIndicator(Vector3 worldPosition)
    {
        indObj.transform.position = worldPosition + new Vector3(0, 1, 0);
    }

    public void Reset()
    {
        
    }
}
