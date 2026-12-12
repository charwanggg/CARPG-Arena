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
    [SerializeField] private HuskTeamBuilder huskTeamBuilder;
    [SerializeField] private MapSelector mapSelector;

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
        if (portInput != null)
            portInput.text = "";
        if (addressInput != null)
            addressInput.text = PlayerPrefs.GetString(AddressPrefKey, "127.0.0.1");
        if (lanIpLabel != null)
            lanIpLabel.text = "Your LAN IP: " + GetLocalLanIPs();

        joinCodeDisplay.gameObject.SetActive(false);
        joinCodeInput.gameObject.SetActive(true);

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
        joinCodeDisplay.gameObject.SetActive(false);
        joinCodeInput.gameObject.SetActive(true);
        SetOnlineControlsInteractable(true);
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
        // This lobby presents LAN and Online as separate sections. Keep both
        // visible; their button handlers select the appropriate transport.
        if (lanPanel != null) lanPanel.SetActive(false);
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

    public async void   OnHostButton()
    {
        ResolveSession();
        if (_isOnlineMode)
        {
            SetStatus("Creating online game...");
            SetOnlineControlsInteractable(false);
            try
            {
                string code = await session.StartHostOnline(mapSelector.GetSelectedMap().MapName,
                    huskTeamBuilder.GetSelectedBuilds());
                joinCodeDisplay.text = "Join Code: " + code;
                joinCodeDisplay.gameObject.SetActive(true);
                joinCodeInput.gameObject.SetActive(false);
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
            SetOnlineControlsInteractable(false);
            try
            {
                await session.JoinHostOnline(code, huskTeamBuilder.GetSelectedBuilds());
                SetStatus("Waiting for the host to start the battle...");
                Debug.Log($"OnConnectButton (online) code: {code}");
            }
            catch (System.Exception e)
            {
                SetOnlineControlsInteractable(true);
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

    public void OnMainMenuClicked()
    {
        SceneTransitionManager.Instance.TransitionToScene("Main Menu");
    } 
}
