using UnityEngine;

public class GameUI : MonoBehaviour
{
    [SerializeField] private RectTransform screenRoot;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public static GameUI Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
    }
    public void OnHostButton()
    {
        Debug.Log("OnHostButton");
    }

    public void OnConnectButton()
    {
        Debug.Log("OnConnectButton");
    }

}
