using UnityEngine;

public class BattleField : MonoBehaviour
{
    private static BattleField instance;
    public static BattleField Instance
    {
        get => instance;
    }
    public int size;
    public float w;
    [SerializeField] private GameObject tile;
    private Space[,] board;
    public Space[,] Board => board;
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
    public void InitializeBattleField()
    {
        board = new Space[3, size];
        for (int i = this.transform.childCount - 1; i >= 0; i--)
        {
            Destroy(this.transform.GetChild(i).gameObject);
        }

        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                GameObject g = Instantiate(tile, this.transform);
                g.GetComponent<Space>().InitializeTile(new Vector2Int(i, j));
                board[j, i] = g.GetComponent<Space>();
            }
        }
    }

    // Update is called once per frame
    void Update()
    {

    }

    public static Vector3 BoardToWorldSpace(Vector2Int boardSpace)
    {
        return BattleField.Instance.Board[boardSpace.x, boardSpace.y].transform.position;
    }
}

