using System;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

/// <summary>
/// Direct-IP Netcode session bootstrap for SURVIVAK PvP.
/// Requires a NetworkManager, UnityTransport and a registered NetworkObject player prefab.
/// This provides transport/session startup; gameplay authority must still be moved server-side.
/// </summary>
[DisallowMultipleComponent]
public class PvPNetworkSession : MonoBehaviour
{
    [SerializeField] private string serverAddress = "127.0.0.1";
    [SerializeField, Min(1)] private ushort serverPort = 7777;
    [SerializeField, Range(1, 30)] private int maxPlayers = 30;
    [SerializeField] private bool requirePlayerPrefab = true;

    private NetworkManager manager;
    private UnityTransport transport;

    public string ServerAddress => serverAddress;
    public ushort ServerPort => serverPort;
    public bool IsListening => manager != null && manager.IsListening;
    public bool IsServer => manager != null && manager.IsServer;
    public bool IsClient => manager != null && manager.IsClient;
    public int ConnectedPlayers => manager != null ? manager.ConnectedClientsIds.Count : 0;
    public event Action<string> OnStatusChanged;

    private void Awake()
    {
        manager = GetComponent<NetworkManager>();
        transport = GetComponent<UnityTransport>();
        if (manager == null) manager = NetworkManager.Singleton;
        if (transport == null && manager != null) transport = manager.GetComponent<UnityTransport>();
        if (manager == null || transport == null)
        {
            Debug.LogError("SURVIVAK: добавь NetworkManager и UnityTransport на один объект с PvPNetworkSession.", this);
            enabled = false;
            return;
        }

        manager.NetworkConfig.ConnectionApproval = true;
        manager.ConnectionApprovalCallback += ApproveConnection;
        manager.OnClientConnectedCallback += HandleClientConnected;
        manager.OnClientDisconnectCallback += HandleClientDisconnected;
    }

    public void SetServerAddress(string address)
    {
        if (IsListening) return;
        if (!string.IsNullOrWhiteSpace(address)) serverAddress = address.Trim();
    }

    public void SetServerPort(int port)
    {
        if (IsListening) return;
        serverPort = (ushort)Mathf.Clamp(port, 1, 65535);
    }

    public bool StartHost()
    {
        if (!CanStart()) return false;
        transport.SetConnectionData("127.0.0.1", serverPort, "0.0.0.0");
        bool started = manager.StartHost();
        Notify(started ? "Хост запущен. Ожидаем игроков." : "Не удалось запустить хост.");
        return started;
    }

    public bool StartDedicatedServer()
    {
        if (!CanStart()) return false;
        transport.SetConnectionData("127.0.0.1", serverPort, "0.0.0.0");
        bool started = manager.StartServer();
        Notify(started ? "PvP-сервер запущен." : "Не удалось запустить сервер.");
        return started;
    }

    public bool Connect()
    {
        if (!CanStart()) return false;
        transport.SetConnectionData(serverAddress, serverPort);
        bool started = manager.StartClient();
        Notify(started ? "Подключаемся к " + serverAddress + ":" + serverPort : "Не удалось начать подключение.");
        return started;
    }

    public void Disconnect()
    {
        if (manager != null && manager.IsListening)
        {
            manager.Shutdown();
            Notify("Соединение закрыто.");
        }
    }

    private bool CanStart()
    {
        if (manager == null || transport == null) return false;
        if (manager.IsListening)
        {
            Notify("Сессия уже запущена.");
            return false;
        }
        if (requirePlayerPrefab && manager.NetworkConfig.PlayerPrefab == null)
        {
            Notify("Не назначен Player Prefab в NetworkManager. Создай сетевой prefab с NetworkObject.");
            return false;
        }
        return true;
    }

    private void ApproveConnection(NetworkManager.ConnectionApprovalRequest request,
        NetworkManager.ConnectionApprovalResponse response)
    {
        bool hasRoom = manager.ConnectedClientsIds.Count < Mathf.Clamp(maxPlayers, 1, 30);
        response.Approved = hasRoom;
        response.CreatePlayerObject = hasRoom;
        response.Pending = false;
        response.Reason = hasRoom ? string.Empty : "Сервер заполнен (максимум 30 игроков).";
    }

    private void HandleClientConnected(ulong clientId)
    {
        Notify("Игрок подключён. Сейчас на сервере: " + manager.ConnectedClientsIds.Count + "/"
            + Mathf.Clamp(maxPlayers, 1, 30));
    }

    private void HandleClientDisconnected(ulong clientId)
    {
        Notify("Игрок отключился. Сейчас на сервере: " + manager.ConnectedClientsIds.Count + "/"
            + Mathf.Clamp(maxPlayers, 1, 30));
    }

    private void Notify(string message)
    {
        Debug.Log("[SURVIVAK NETWORK] " + message, this);
        OnStatusChanged?.Invoke(message);
    }

    private void OnDestroy()
    {
        if (manager == null) return;
        manager.ConnectionApprovalCallback -= ApproveConnection;
        manager.OnClientConnectedCallback -= HandleClientConnected;
        manager.OnClientDisconnectCallback -= HandleClientDisconnected;
    }
}
