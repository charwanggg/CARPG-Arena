using UnityEngine;

public class Space : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public IBoardEntity onThisSpace;
    public Vector2Int boardPosition;
    public IFieldCondition fieldCondition {get; private set;}
    [SerializeField] private Material mat1;
    [SerializeField] private Material mat2;

    public System.Action<IBoardEntity> OnEnterEvent;
    public System.Action<IBoardEntity> OnExitEvent;
    private bool hoverActive;
    void Start()
    {
        
    }
    private Vector3 normalScale;
    private Vector3 normalPosition;
    private bool punched;

    void Update()
    {
        // Always lerp toward target
        if (punched) {
            transform.localScale = Vector3.Lerp(
                transform.localScale,
                normalScale,
                Time.deltaTime * 6f
            );

            transform.position = Vector3.Lerp(
                transform.position,
                normalPosition,
                Time.deltaTime * 6f
            );

            // If we're very close and target is not normal, reset it
            if (Vector3.Distance(transform.localScale, normalScale) < 0.01f)
            {
                transform.localScale = normalScale;
                transform.position = normalPosition;
                punched = false;
            }
        }
    }

    public void PunchScale(float multiplier)
    {
        transform.localScale = normalScale * multiplier;
        transform.position = new Vector3(transform.position.x, transform.position.y + 0.5f, transform.position.z);
        punched = true;
    }

    public void InitializeTile(Vector2Int bp)
    {
        this.transform.position = new Vector3(bp.y * BattleField.Instance.meter, 0, bp.x * BattleField.Instance.distBetweenLanes);
        boardPosition = bp;
        // if ((boardPosition.x / 5) % 2 == 0)
        if ((boardPosition.y % 2 == 0 && boardPosition.x % 2 == 0) ||
        (boardPosition.y % 2 == 1 && boardPosition.x % 2 == 1))
        {
            this.GetComponentInChildren<MeshRenderer>().materials = new Material[] { mat1 };
        }
        else
        {
            this.GetComponentInChildren<MeshRenderer>().materials = new Material[] { mat2 };
        }
        normalScale = transform.localScale;
        normalPosition = transform.position;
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

    public void OnEntityEnter(IBoardEntity c, Space from)
    {
        Debug.Log("Entity " + c + " entered space " + boardPosition);
        OnEnterEvent?.Invoke(c);
        fieldCondition?.HandleEnter(c, from);
    }

    public void OnEntityExit(IBoardEntity c, Space to)
    {
        OnExitEvent?.Invoke(c);
        fieldCondition?.HandleExit(c, to);
    }    
    
}