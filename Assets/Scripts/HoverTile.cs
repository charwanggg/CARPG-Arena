using UnityEngine;

public class HoverTile : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public float maxDistance = 100f;
    public LayerMask layerMask;
    private GameObject lastHitObject;

    [SerializeField] private Material high1;
    [SerializeField] private Material high2;
    [SerializeField] private Material low1;
    [SerializeField] private Material low2;
    [SerializeField] private Material outliner;

    private bool hoverActive;

    void Start()
    {
       
    }

    private void OnHoverEnter(GameObject obj) {
        Material newBase;
        if (obj.transform.position.x % 2 == 0)
        {
            newBase = high1;
        }
        else
        {
            newBase = high2;
        }
        obj.GetComponent<MeshRenderer>().materials = new Material[2]{outliner, newBase};
    }

    private void OnHoverStay(GameObject obj)
    {
        
    }

    private void OnHoverExit(GameObject obj)
    {
        Material newBase;
        if (obj.transform.position.x % 2 == 0)
        {
            newBase = low1;
        }
        else
        {
            newBase = low2;
        }
        obj.GetComponent<MeshRenderer>().materials = new Material[1] { newBase };
    }

    // Update is called once per frame
    void Update()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, maxDistance, layerMask)) {
            GameObject hitObject = hit.collider.gameObject;
            //print(hitObject);

            if (hitObject != lastHitObject)
            {
                if (lastHitObject != null)
                {
                    OnHoverExit(lastHitObject);
                }
                OnHoverEnter(hitObject);
                lastHitObject = hitObject;
            }
            else
            {
                OnHoverStay(hitObject);
            }
        }
        else if (lastHitObject != null)
        {
            OnHoverExit(lastHitObject);
            lastHitObject = null;
        }
    }
}
