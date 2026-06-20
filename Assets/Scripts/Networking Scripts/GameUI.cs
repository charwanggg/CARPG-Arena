using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using TMPro;
using UnityEngine;

public class NetworkLobbyUI : MonoBehaviour
{
    private const ushort DefaultPort = 6767;
    private const string PortPrefKey = "Net.Port";
    private const string AddressPrefKey = "Net.Address";
    private const string OnlineModePrefKey = "Net.OnlineMode";

    // LAN panel — shown in LAN mode
    [Header("LAN Module")]
    [SerializeField] private GameObject lanPanel;
    [SerializeField] private TMP_InputField addressInput;
    [SerializeField] private TMP_InputField portInput;
    [SerializeField] private TMP_Text lanIpLabel;

    // Online panel — shown in Online mode
    [Header("Online Module")]
    [SerializeField] private GameObject onlinePanel;
    [SerializeField] private TMP_Text joinCodeDisplay;      // host: shows generated code
    [SerializeField] private TMP_InputField joinCodeInput;  // guest: enter code to join

    [SerializeField] private RectTransform screenRoot;
    [SerializeField] private TMP_Text statusLabel;

    public static NetworkLobbyUI Instance { get; private set; }

    public Server server;
    public Client client;
    public NetworkSession session;

    private bool _isOnlineMode;

    private void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        _isOnlineMode = PlayerPrefs.GetInt(OnlineModePrefKey, 0) == 1;

        if (portInput != null)
            portInput.text = PlayerPrefs.GetInt(PortPrefKey, DefaultPort).ToString();
        if (addressInput != null)
            addressInput.text = PlayerPrefs.GetString(AddressPrefKey, "127.0.0.1");
        if (lanIpLabel != null)
            lanIpLabel.text = "Your LAN IP: " + GetLocalLanIPs();

        RefreshModeUI();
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
        SetStatus(string.Empty);
    }

    // Called by a UI Toggle or two mode-select buttons.
    public void OnSetOnlineMode(bool isOnline)
    {
        _isOnlineMode = isOnline;
        PlayerPrefs.SetInt(OnlineModePrefKey, isOnline ? 1 : 0);
        RefreshModeUI();
    }

    private void RefreshModeUI()
    {
        if (lanPanel != null) lanPanel.SetActive(!_isOnlineMode);
        if (onlinePanel != null) onlinePanel.SetActive(_isOnlineMode);
        if (joinCodeDisplay != null) joinCodeDisplay.text = string.Empty;
        SetStatus(string.Empty);
    }

    public async void OnHostButton()
    {
        ResolveSession();
        if (_isOnlineMode)
        {
            SetStatus("Creating online game...");
            try
            {
                string code = await session.StartHostOnline();
                if (joinCodeDisplay != null) joinCodeDisplay.text = "Join Code: " + code;
                SetStatus(string.Empty);
                Debug.Log($"OnHostButton (online) join code: {code}");
            }
            catch (System.Exception e)
            {
                SetStatus("Error: " + e.Message);
                Debug.LogError("StartHostOnline failed: " + e);
            }
        }
        else
        {
            ushort port = ReadPort();
            PlayerPrefs.SetInt(PortPrefKey, port);
            session.StartHost(port);
            Debug.Log($"OnHostButton (LAN port {port})");
        }
    }

    public async void OnConnectButton()
    {
        ResolveSession();
        if (_isOnlineMode)
        {
            string code = joinCodeInput != null ? joinCodeInput.text.Trim() : string.Empty;
            if (string.IsNullOrEmpty(code))
            {
                SetStatus("Enter a join code first.");
                return;
            }
            SetStatus("Joining online game...");
            try
            {
                await session.JoinHostOnline(code);
                SetStatus(string.Empty);
                Debug.Log($"OnConnectButton (online) code: {code}");
            }
            catch (System.Exception e)
            {
                SetStatus("Error: " + e.Message);
                Debug.LogError("JoinHostOnline failed: " + e);
            }
        }
        else
        {
            ushort port = ReadPort();
            string address = addressInput != null ? addressInput.text : "127.0.0.1";
            PlayerPrefs.SetInt(PortPrefKey, port);
            PlayerPrefs.SetString(AddressPrefKey, address);
            session.JoinHost(address, port);
            Debug.Log($"OnConnectButton (LAN {address}:{port})");
        }
    }

    public void OnDisconnectButton()
    {
        ResolveSession();
        session.Leave();
        Debug.Log("OnDisconnectButton");
    }

    private void SetStatus(string msg)
    {
        if (statusLabel != null) statusLabel.text = msg;
    }

    private void ResolveSession()
    {
        if (session == null) session = NetworkSession.Instance;
    }

    private ushort ReadPort()
    {
        if (portInput == null) return DefaultPort;
        if (ushort.TryParse(portInput.text, out ushort parsed) && parsed > 0)
            return parsed;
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
