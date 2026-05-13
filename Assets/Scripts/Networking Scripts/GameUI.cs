using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using TMPro;
using UnityEngine;

public class GameUI : MonoBehaviour
{
    private const ushort DefaultPort = 6767;
    private const string PortPrefKey = "Net.Port";
    private const string AddressPrefKey = "Net.Address";

    [SerializeField] private RectTransform screenRoot;
    [SerializeField] private TMP_InputField addressInput;
    [SerializeField] private TMP_InputField portInput;
    [SerializeField] private TMP_Text lanIpLabel;

    public static GameUI Instance { get; private set; }

    public Server server;
    public Client client;
    public NetworkSession session;

    private void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (portInput != null)
        {
            portInput.text = PlayerPrefs.GetInt(PortPrefKey, DefaultPort).ToString();
        }
        if (addressInput != null)
        {
            addressInput.text = PlayerPrefs.GetString(AddressPrefKey, "127.0.0.1");
        }
        if (lanIpLabel != null)
        {
            lanIpLabel.text = "Your LAN IP: " + GetLocalLanIPs();
        }
        ResolveSession();
        if (session != null)
        {
            session.OnMatchReady += HandleMatchReady;
            session.OnDisconnected += HandleDisconnected;
        }
    }

    private void OnDestroy()
    {
        if (session != null)
        {
            session.OnMatchReady -= HandleMatchReady;
            session.OnDisconnected -= HandleDisconnected;
        }
    }

    private void HandleMatchReady()
    {
        if (screenRoot != null) screenRoot.gameObject.SetActive(false);
    }

    private void HandleDisconnected()
    {
        if (screenRoot != null) screenRoot.gameObject.SetActive(true);
    }

    public void OnHostButton()
    {
        ushort port = ReadPort();
        PlayerPrefs.SetInt(PortPrefKey, port);
        ResolveSession();
        session.StartHost(port);
        Debug.Log($"OnHostButton (port {port})");
    }

    public void OnConnectButton()
    {
        ushort port = ReadPort();
        string address = addressInput != null ? addressInput.text : "127.0.0.1";
        PlayerPrefs.SetInt(PortPrefKey, port);
        PlayerPrefs.SetString(AddressPrefKey, address);
        ResolveSession();
        session.JoinHost(address, port);
        Debug.Log($"OnConnectButton ({address}:{port})");
    }

    public void OnDisconnectButton()
    {
        ResolveSession();
        session.Leave();
        Debug.Log("OnDisconnectButton");
    }

    private void ResolveSession()
    {
        if (session == null) session = NetworkSession.Instance;
    }

    private ushort ReadPort()
    {
        if (portInput == null) return DefaultPort;
        if (ushort.TryParse(portInput.text, out ushort parsed) && parsed > 0)
        {
            return parsed;
        }
        return DefaultPort;
    }

    private static string GetLocalLanIPs()
    {
        StringBuilder sb = new StringBuilder();
        try
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

                foreach (UnicastIPAddressInformation ip in ni.GetIPProperties().UnicastAddresses)
                {
                    if (ip.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    if (IPAddress.IsLoopback(ip.Address)) continue;
                    if (sb.Length > 0) sb.Append(", ");
                    sb.Append(ip.Address.ToString());
                }
            }
        }
        catch (System.Exception e)
        {
            return "(unavailable: " + e.Message + ")";
        }
        return sb.Length == 0 ? "(none)" : sb.ToString();
    }
}
