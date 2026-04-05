using System.Net.Security;
using TMPro;
using UnityEngine;

public class GameUI : MonoBehaviour
{
    [SerializeField] private RectTransform screenRoot;
    [SerializeField] private TMP_InputField addressInput;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public static GameUI Instance { get; private set; }

    public Server server;
    public Client client;

    private void Awake()
    {
        Instance = this;
    }
    public void OnHostButton()
    {
        server.Init(6767);
        client.Init("127.0.0.1", 6767);
        //menuAnimator.setTrigger("HostMenu");
        Debug.Log("OnHostButton");
    }

    public void OnConnectButton()
    {
        client.Init(addressInput.text, 6767);
        Debug.Log("OnConnectButton");
    }

    //Create client/server shutdown system later

}
