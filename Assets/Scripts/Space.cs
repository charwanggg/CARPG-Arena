using UnityEngine;

public class Space : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public IUnit onThisSpace;
    public Vector2Int boardPosition;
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

    private void OnHoverEnter(GameObject obj)
    {
    }

    private void OnHoverStay(GameObject obj)
    {

    }

    private void OnHoverExit(GameObject obj)
    {
    }

    // Update is called once per frame
    void Update()
    {
        // Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        // RaycastHit hit;

        // if (Physics.Raycast(ray, out hit, maxDistance, layerMask)) {
        //     GameObject hitObject = hit.collider.gameObject;
        //     //print(hitObject);

        //     if (hitObject != lastHitObject)
        //     {
        //         if (lastHitObject != null)
        //         {
        //             OnHoverExit(lastHitObject);
        //         }
        //         OnHoverEnter(hitObject);
        //         lastHitObject = hitObject;
        //     }
        //     else
        //     {
        //         OnHoverStay(hitObject);
        //     }
        // }
        // else if (lastHitObject != null)
        // {
        //     OnHoverExit(lastHitObject);
        //     lastHitObject = null;
        // }
    }
    
    
}