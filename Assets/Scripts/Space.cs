using UnityEngine;

public class Space : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public IBoardEntity onThisSpace;
    public Vector2Int boardPosition;
    public IFieldCondition fieldCondition {get; private set;}
    [SerializeField] private Material mat1;
    [SerializeField] private Material mat2;
    private bool hoverActive;
    void Start()
    {
        
    }

    public void InitializeTile(Vector2Int bp)
    {
        this.transform.position = new Vector3(bp.y * BattleField.Instance.meter, 0, bp.x * BattleField.Instance.distBetweenLanes);
        boardPosition = bp;
        // if ((boardPosition.x / 5) % 2 == 0)
        if ((boardPosition.y % 2 == 0 && boardPosition.x % 2 == 0) ||
        (boardPosition.y % 2 == 1 && boardPosition.x % 2 == 1))
        {
            this.GetComponent<MeshRenderer>().materials = new Material[] { mat1 };
        }
        else
        {
            this.GetComponent<MeshRenderer>().materials = new Material[] { mat2 };
        }
    }

    public void ApplyFieldCondition(IFieldCondition fc)
    {
        fieldCondition = fc;
        fieldCondition.HandleApply(this);
    }
    public void RemoveFieldCondition()
    {
        fieldCondition.HandleRemove();
        fieldCondition = null;
    }

    public void OnCharacterEnter(IBoardEntity c, Space from)
    {
        fieldCondition?.HandleEnter(c, from);
    }

    public void OnCharacterExit(IBoardEntity c, Space to)
    {
        fieldCondition?.HandleExit(c, to);
    }

    // Update is called once per frame
    void Update()
    {

    }
    
    
}