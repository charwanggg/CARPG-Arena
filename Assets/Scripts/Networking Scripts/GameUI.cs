using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
    [SerializeField] private Button onlineHostButton;
    [SerializeField] private Button onlineConnectButton;

    [SerializeField] private RectTransform screenRoot;
    [SerializeField] private TMP_Text statusLabel;

    public static NetworkLobbyUI Instance { get; private set; }

    public Server server;
    public Client client;
    public NetworkSession session;

    private bool _isOnlineMode;
    private bool lastAttemptWasHost;
    private bool lanConnectionPending;
    private string savedLanAddress = "127.0.0.1";

    private void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (portInput != null)
        {
            portInput.text = PlayerPrefs.GetInt(PortPrefKey, DefaultPort).ToString();
            portInput.gameObject.SetActive(true);
        }
        savedLanAddress = PlayerPrefs.GetString(AddressPrefKey, "127.0.0.1");
        if (addressInput != null)
            addressInput.text = savedLanAddress;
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
        lanConnectionPending = false;
        if (screenRoot != null) screenRoot.gameObject.SetActive(false);
    }

    private void HandleDisconnected()
    {
        lanConnectionPending = false;
        if (screenRoot != null) screenRoot.gameObject.SetActive(true);
        SetLanHostingState(false);
        SetOnlineControlsInteractable(true);
        SetStatus(session != null ? session.LastDisconnectReason : "Disconnected.");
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
        // This lobby presents LAN and Online as separate sections. Keep both
        // visible; their button handlers select the appropriate transport.
        if (lanPanel != null) lanPanel.SetActive(true);
        if (onlinePanel != null) onlinePanel.SetActive(true);
        if (joinCodeDisplay != null) joinCodeDisplay.text = string.Empty;
        SetOnlineControlsInteractable(true);
        SetStatus(string.Empty);
    }

    private void SetOnlineControlsInteractable(bool interactable)
    {
        if (joinCodeInput != null) joinCodeInput.interactable = interactable;
        if (onlineHostButton != null) onlineHostButton.interactable = interactable;
        if (onlineConnectButton != null) onlineConnectButton.interactable = interactable;
    }

    public void OnHostOnlineButton()
    {
        _isOnlineMode = true;
        OnHostButton();
    }

    public void OnConnectOnlineButton()
    {
        _isOnlineMode = true;
        OnConnectButton();
    }

    public void OnHostLanButton()
    {
        _isOnlineMode = false;
        OnHostButton();
    }

    public void OnConnectLanButton()
    {
        _isOnlineMode = false;
        OnConnectButton();
    }

    public async void OnHostButton()
    {
        lastAttemptWasHost = true;
        ResolveSession();
        if (_isOnlineMode)
        {
            SetStatus("Creating online game...");
            SetOnlineControlsInteractable(false);
            try
            {
                string code = await session.StartHostOnline();
                if (joinCodeDisplay != null) joinCodeDisplay.text = "Join Code: " + code;
                SetStatus("Hosting game — waiting for opponent...");
                Debug.Log($"OnHostButton (online) join code: {code}");
            }
            catch (System.Exception e)
            {
                SetOnlineControlsInteractable(true);
                SetStatus("Error: " + e.Message);
                Debug.LogError("StartHostOnline failed: " + e);
            }
        }
        else
        {
            ushort port = ReadPort();
            PlayerPrefs.SetInt(PortPrefKey, port);
            if (!session.StartHost(port))
            {
                SetLanHostingState(false);
                SetStatus($"Port {port} is already in use. Close the other host or choose another port.");
                return;
            }
            SetLanHostingState(true, port);
            SetStatus($"Hosting LAN game on UDP port {port} — waiting for opponent...");
            Debug.Log($"OnHostButton (LAN port {port})");
        }
    }

    public async void OnConnectButton()
    {
        lastAttemptWasHost = false;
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
            if (lanConnectionPending || (session != null && session.IsConnected))
            {
                SetStatus("Already connecting or connected.");
                return;
            }

            ushort port = ReadPort();
            string address = addressInput != null ? addressInput.text.Trim() : string.Empty;
            if (string.IsNullOrWhiteSpace(address)) address = "127.0.0.1";
            PlayerPrefs.SetInt(PortPrefKey, port);
            PlayerPrefs.SetString(AddressPrefKey, address);
            savedLanAddress = address;
            SetStatus($"Connecting to {address}:{port}...");
            lanConnectionPending = true;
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

    public void OnRematchButton()
    {
        ResolveSession();
        SetStatus(lastAttemptWasHost ? "Creating rematch..." : "Rejoining rematch...");
        if (lastAttemptWasHost) OnHostButton();
        else OnConnectButton();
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

    private void SetLanHostingState(bool hosting, ushort port = DefaultPort)
    {
        if (addressInput != null)
        {
            addressInput.interactable = !hosting;
            addressInput.text = hosting ? $"Hosting on UDP port {port}" : savedLanAddress;
        }
        if (portInput != null)
        {
            portInput.text = port.ToString();
            portInput.interactable = !hosting;
            portInput.gameObject.SetActive(true);
        }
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
