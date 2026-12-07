using UnityEngine;

public class RestingPlayerController : MonoBehaviour
{
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Camera uiCamera;
    [SerializeField] private RectTransform maincanvas;
    [SerializeField] private LayerMask unitsLayer;
    [SerializeField] private RestingHusk RestingHusks;
    [SerializeField] private TriangleIndicator arrowIndicator;
    public PlayerInput Input => _input;
    private PlayerInput _input;
    private void Awake()
    {
        _input = new PlayerInput();
        _input.Enable();
       
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //Set Up PlayerInput
        //On Input Pointer Clicked, raycast Units Layer for 
        //GetHuskByGameObject
        //
        arrowIndicator.SetPosition(WorldToCanvasSpace(RestingHusks.restingHuskHeroes[0].transform.position + new Vector3(0f, 3f, 0f))); 
        _input.Player.Click.started += _ =>
        {
            Vector2 pos = _input.Player.Point.ReadValue<Vector2>(); 
            Physics.Raycast(Camera.main.ScreenPointToRay(pos), out RaycastHit hit, 100f, unitsLayer);
            if (hit.collider != null)
            {
                GameObject g = hit.collider.gameObject.transform.root.gameObject;
                Debug.Log(g);
                var husk = RestingHusks.GetHuskByGameObject(g);
                if (husk != null)
                {
                    SinglePlayerCampaignManager.Instance.SelectHusk(husk);
                    arrowIndicator.SetPosition(WorldToCanvasSpace(g.transform.position + new Vector3(0f, 3f, 0f))); 
                }
                else
                {
                    Debug.Log("No Husk Found");
                }
                
            }
        };
    }

    public void ContinueToNextScene() {
        SinglePlayerCampaignManager.Instance.GoToNextLevel();
    }

    public Vector2 WorldToCanvasSpace(Vector3 worldSpace)
    {
        Vector3 ViewportPosition = mainCamera.WorldToViewportPoint(worldSpace);
        Vector2 localPoint =new Vector2(
        (ViewportPosition.x * maincanvas.sizeDelta.x)-(maincanvas.sizeDelta.x*0.5f),
        (ViewportPosition.y * maincanvas.sizeDelta.y)-(maincanvas.sizeDelta.y*0.5f));
        return localPoint;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

}
