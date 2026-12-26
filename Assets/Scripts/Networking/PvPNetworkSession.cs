using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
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
    [SerializeField] private bool autoStartDedicatedServer;
    [Header("Account authentication")]
    [SerializeField] private bool requireAccountToken = true;
    [SerializeField] private string tokenSigningSecret = "";
    private string pendingAuthToken = "";
    private readonly Dictionary<ulong, AuthClaims> approvedAccounts = new Dictionary<ulong, AuthClaims>();

    [Serializable] private class AuthClaims { public string sub = ""; public string name = ""; public long exp; }

    private NetworkManager manager;
    private UnityTransport transport;

    public string ServerAddress => serverAddress;
    public ushort ServerPort => serverPort;
    public bool IsListening => manager != null && manager.IsListening;
    public bool IsServer => manager != null && manager.IsServer;
    public bool IsClient => manager != null && manager.IsClient;
    public int ConnectedPlayers => manager != null ? manager.ConnectedClientsIds.Count : 0;
    public event Action<string> OnStatusChanged;

    public void SetAuthToken(string token) { if (!IsListening) pendingAuthToken = token ?? string.Empty; }
    public string GetAccountId(ulong clientId) => approvedAccounts.TryGetValue(clientId, out AuthClaims claims) ? claims.sub : string.Empty;
    public bool RequiresAccountToken => requireAccountToken;

    private void Awake()
    {
        if (string.IsNullOrWhiteSpace(tokenSigningSecret))
            tokenSigningSecret = Environment.GetEnvironmentVariable("SURVIVAK_TOKEN_SECRET") ?? string.Empty;
        if (string.Equals(Environment.GetEnvironmentVariable("SURVIVAK_REQUIRE_AUTH"), "1", StringComparison.Ordinal))
            requireAccountToken = true;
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

    private void Start()
    {
        bool commandLineServer = false;
        foreach (string argument in Environment.GetCommandLineArgs())
            if (string.Equals(argument, "-survivak-server", StringComparison.OrdinalIgnoreCase))
                commandLineServer = true;
        if (autoStartDedicatedServer || commandLineServer) StartDedicatedServer();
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
        if (requireAccountToken) { Notify("Локальный Host отключён при обязательной авторизации. Запусти Dedicated Server."); return false; }
        if (!CanStart()) return false;
        transport.SetConnectionData("127.0.0.1", serverPort, "0.0.0.0");
        bool started = manager.StartHost();
        Notify(started ? "Хост запущен. Ожидаем игроков." : "Не удалось запустить хост.");
        return started;
    }

    public bool StartDedicatedServer()
    {
        if (requireAccountToken && (string.IsNullOrWhiteSpace(tokenSigningSecret) || Encoding.UTF8.GetByteCount(tokenSigningSecret) < 32))
        { Notify("Для обязательной авторизации задай SURVIVAK_TOKEN_SECRET (минимум 32 байта)."); return false; }
        if (!CanStart()) return false;
        transport.SetConnectionData("127.0.0.1", serverPort, "0.0.0.0");
        bool started = manager.StartServer();
        Notify(started ? "PvP-сервер запущен." : "Не удалось запустить сервер.");
        return started;
    }

    public bool Connect()
    {
        if (!CanStart()) return false;
        if (requireAccountToken && string.IsNullOrWhiteSpace(pendingAuthToken))
        { Notify("Сначала войди в аккаунт."); return false; }
        manager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(pendingAuthToken ?? string.Empty);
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
        AuthClaims claims = null;
        bool authenticated = !requireAccountToken || TryValidateToken(request.Payload, out claims);
        response.Approved = hasRoom && authenticated;
        response.CreatePlayerObject = hasRoom && authenticated;
        response.Pending = false;
        response.Reason = !hasRoom ? "Сервер заполнен (максимум 30 игроков)." :
            (!authenticated ? "Требуется действующий аккаунт SURVIVAK." : string.Empty);
        if (hasRoom && authenticated && claims != null)
            approvedAccounts[request.ClientNetworkId] = claims;
    }

    private void HandleClientConnected(ulong clientId)
    {
        if (IsServer && approvedAccounts.TryGetValue(clientId, out AuthClaims claims) &&
            manager.ConnectedClients.TryGetValue(clientId, out NetworkClient client) && client.PlayerObject != null)
        {
            PvPPlayerIdentity identity = client.PlayerObject.GetComponent<PvPPlayerIdentity>();
            if (identity != null) identity.Configure(claims.sub, claims.name, identity.FactionId);
        }
        Notify("Игрок подключён. Сейчас на сервере: " + manager.ConnectedClientsIds.Count + "/"
            + Mathf.Clamp(maxPlayers, 1, 30));
    }

    private void HandleClientDisconnected(ulong clientId)
    {
        approvedAccounts.Remove(clientId);
        Notify("Игрок отключился. Сейчас на сервере: " + manager.ConnectedClientsIds.Count + "/"
            + Mathf.Clamp(maxPlayers, 1, 30));
    }


    private bool TryValidateToken(byte[] payload, out AuthClaims claims)
    {
        claims = null;
        if (string.IsNullOrWhiteSpace(tokenSigningSecret) || Encoding.UTF8.GetByteCount(tokenSigningSecret) < 32 ||
            payload == null || payload.Length == 0 || payload.Length > 4096) return false;
        string token = Encoding.UTF8.GetString(payload);
        string[] parts = token.Split('.');
        if (parts.Length != 2) return false;
        try
        {
            byte[] expected;
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(tokenSigningSecret)))
                expected = hmac.ComputeHash(Encoding.UTF8.GetBytes(parts[0]));
            byte[] supplied = FromBase64Url(parts[1]);
            if (expected.Length != supplied.Length) return false;
            int difference = 0;
            for (int i = 0; i < expected.Length; i++) difference |= expected[i] ^ supplied[i];
            if (difference != 0) return false;
            byte[] json = FromBase64Url(parts[0]);
            claims = JsonUtility.FromJson<AuthClaims>(Encoding.UTF8.GetString(json));
            if (claims == null || string.IsNullOrWhiteSpace(claims.sub) || string.IsNullOrWhiteSpace(claims.name) ||
                claims.exp <= DateTimeOffset.UtcNow.ToUnixTimeSeconds()) { claims = null; return false; }
            return true;
        }
        catch { claims = null; return false; }
    }

    private static byte[] FromBase64Url(string value)
    {
        string normalized = value.Replace('-', '+').Replace('_', '/');
        normalized = normalized.PadRight(normalized.Length + (4 - normalized.Length % 4) % 4, '=');
        return Convert.FromBase64String(normalized);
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
