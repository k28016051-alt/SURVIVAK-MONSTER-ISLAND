using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

/// <summary>Локальный прототип чата. Для сообщений между устройствами нужен сервер.</summary>
[DisallowMultipleComponent]
public class PlayerChatManager : NetworkBehaviour
{
    public enum ChatChannel { Global, Clan, Private }

    [Serializable]
    public class ChatMessage
    {
        public ChatChannel channel;
        public string senderId;
        public string senderName;
        public string recipientId;
        public string clanId;
        public string message;
        public long utcTicks;
    }

    [Serializable] private class SaveData { public List<ChatMessage> messages = new List<ChatMessage>(); }

    [SerializeField] private string localPlayerId = "local_player";
    [SerializeField] private string localPlayerName = "Выживший";
    [SerializeField, Range(20, 500)] private int maxMessages = 200;
    [SerializeField] private ClanSystem clanSystem;
    private const string SaveKey = "SURVIVAK_CHAT_V1";
    private readonly List<ChatMessage> messages = new List<ChatMessage>();
    private float nextNetworkMessageTime;
    private bool IsNetworkManaged => GetComponent<NetworkObject>() != null;

    public event Action OnChatChanged;
    public string LocalPlayerId => localPlayerId;
    public string LocalPlayerName => localPlayerName;
    public IReadOnlyList<ChatMessage> Messages => messages;

    private void Awake()
    {
        if (clanSystem == null) clanSystem = FindFirstObjectByType<ClanSystem>();
        if (!IsNetworkManaged) Load();
    }

    public override void OnNetworkSpawn()
    {
        PvPPlayerIdentity identity = GetComponent<PvPPlayerIdentity>();
        if (identity != null) ConfigureIdentity(identity.PlayerId, identity.DisplayName);
    }

    public void ConfigureIdentity(string playerId, string playerName)
    {
        if (!string.IsNullOrWhiteSpace(playerId)) localPlayerId = playerId.Trim();
        if (!string.IsNullOrWhiteSpace(playerName)) localPlayerName = playerName.Trim();
    }

    public bool SendGlobal(string text, out string error)
    {
        if (IsNetworkManaged && IsSpawned)
        {
            if (!IsOwner) { error = "Отправлять сообщения может только владелец игрока."; return false; }
            SendNetworkMessageServerRpc((int)ChatChannel.Global, "", text);
            error = ""; return true;
        }
        return AddMessage(ChatChannel.Global, text, string.Empty, string.Empty, out error);
    }

    public bool SendClan(string text, out string error)
    {
        if (IsNetworkManaged && IsSpawned)
        {
            PvPPlayerIdentity identity = GetComponent<PvPPlayerIdentity>();
            if (!IsOwner || identity == null || string.IsNullOrWhiteSpace(identity.FactionId))
            { error = "Для кланового чата нужно состоять в клане."; return false; }
            SendNetworkMessageServerRpc((int)ChatChannel.Clan, "", text);
            error = ""; return true;
        }
        ClanSystem.Clan clan = clanSystem != null ? clanSystem.FindClanForPlayer(localPlayerId) : null;
        if (clan == null) { error = "Для кланового чата нужно состоять в клане."; return false; }
        return AddMessage(ChatChannel.Clan, text, string.Empty, clan.id, out error);
    }

    public bool SendPrivate(string recipientId, string text, out string error)
    {
        recipientId = Clean(recipientId);
        if (recipientId.Length == 0 || recipientId == localPlayerId)
        { error = "Укажи ID другого игрока."; return false; }
        if (IsNetworkManaged && IsSpawned)
        {
            if (!IsOwner) { error = "Отправлять сообщения может только владелец игрока."; return false; }
            SendNetworkMessageServerRpc((int)ChatChannel.Private, recipientId, text);
            error = ""; return true;
        }
        return AddMessage(ChatChannel.Private, text, recipientId, string.Empty, out error);
    }

    [ServerRpc]
    private void SendNetworkMessageServerRpc(int channelValue, string recipientId, string rawText)
    {
        if (!IsServer || channelValue < 0 || channelValue > 2 || Time.time < nextNetworkMessageTime) return;
        string text = Clean(rawText);
        if (text.Length == 0 || text.Length > 240) return;
        PvPPlayerIdentity sender = GetComponent<PvPPlayerIdentity>();
        if (sender == null || string.IsNullOrWhiteSpace(sender.PlayerId)) return;
        ChatChannel channel = (ChatChannel)channelValue;
        string clanId = channel == ChatChannel.Clan ? sender.FactionId : "";
        if (channel == ChatChannel.Clan && string.IsNullOrWhiteSpace(clanId)) return;
        List<ulong> recipients = new List<ulong>();
        if (channel == ChatChannel.Global) recipients.AddRange(NetworkManager.ConnectedClientsIds);
        else if (channel == ChatChannel.Clan)
        {
            foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
            {
                PvPPlayerIdentity identity = client.PlayerObject != null ? client.PlayerObject.GetComponent<PvPPlayerIdentity>() : null;
                if (identity != null && identity.FactionId == clanId) recipients.Add(client.ClientId);
            }
        }
        else
        {
            recipientId = Clean(recipientId);
            if (recipientId.Length == 0 || recipientId == sender.PlayerId) return;
            foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
            {
                PvPPlayerIdentity identity = client.PlayerObject != null ? client.PlayerObject.GetComponent<PvPPlayerIdentity>() : null;
                if (identity != null && identity.PlayerId == recipientId) recipients.Add(client.ClientId);
            }
            if (!recipients.Contains(OwnerClientId)) recipients.Add(OwnerClientId);
        }
        if (recipients.Count == 0) return;
        nextNetworkMessageTime = Time.time + 0.35f;
        ReceiveNetworkMessageClientRpc(channelValue, sender.PlayerId, sender.DisplayName,
            channel == ChatChannel.Private ? recipientId : "", clanId, text, DateTime.UtcNow.Ticks,
            new ClientRpcParams { Send = new ClientRpcSendParams { TargetClientIds = recipients.ToArray() } });
    }

    [ClientRpc]
    private void ReceiveNetworkMessageClientRpc(int channelValue, string senderId, string senderName,
        string recipientId, string clanId, string text, long utcTicks, ClientRpcParams rpcParams = default)
    {
        NetworkManager manager = NetworkManager.Singleton;
        if (manager == null || manager.LocalClient == null || manager.LocalClient.PlayerObject == null) return;
        PlayerChatManager local = manager.LocalClient.PlayerObject.GetComponent<PlayerChatManager>();
        if (local == null) return;
        PvPPlayerIdentity identity = local.GetComponent<PvPPlayerIdentity>();
        if (identity != null) local.ConfigureIdentity(identity.PlayerId, identity.DisplayName);
        if ((ChatChannel)channelValue == ChatChannel.Private &&
            local.localPlayerId != senderId && local.localPlayerId != recipientId) return;
        local.AddReceivedMessage((ChatChannel)channelValue, senderId, senderName, recipientId, clanId, text, utcTicks);
    }

    private void AddReceivedMessage(ChatChannel channel, string senderId, string senderName,
        string recipientId, string clanId, string text, long utcTicks)
    {
        messages.Add(new ChatMessage { channel = channel, senderId = senderId, senderName = senderName,
            recipientId = recipientId, clanId = clanId, message = text, utcTicks = utcTicks });
        while (messages.Count > maxMessages) messages.RemoveAt(0);
        OnChatChanged?.Invoke();
    }

    private bool AddMessage(ChatChannel channel, string text, string recipientId, string clanId, out string error)
    {
        error = string.Empty;
        text = Clean(text);
        if (text.Length == 0) { error = "Напиши сообщение."; return false; }
        if (text.Length > 240) { error = "Максимум 240 символов."; return false; }

        messages.Add(new ChatMessage
        {
            channel = channel,
            senderId = localPlayerId,
            senderName = localPlayerName,
            recipientId = recipientId,
            clanId = clanId,
            message = text,
            utcTicks = DateTime.UtcNow.Ticks
        });
        while (messages.Count > maxMessages) messages.RemoveAt(0);
        Save();
        OnChatChanged?.Invoke();
        return true;
    }

    public List<ChatMessage> GetVisibleMessages(ChatChannel channel)
    {
        List<ChatMessage> result = new List<ChatMessage>();
        PvPPlayerIdentity networkIdentity = GetComponent<PvPPlayerIdentity>();
        if (IsNetworkManaged && IsSpawned && networkIdentity != null)
        {
            localPlayerId = networkIdentity.PlayerId;
            localPlayerName = networkIdentity.DisplayName;
        }
        string clanId = IsNetworkManaged && IsSpawned && networkIdentity != null ? networkIdentity.FactionId : string.Empty;
        if (!(IsNetworkManaged && IsSpawned) && channel == ChatChannel.Clan && clanSystem != null)
        {
            ClanSystem.Clan clan = clanSystem.FindClanForPlayer(localPlayerId);
            if (clan != null) clanId = clan.id;
        }

        foreach (ChatMessage item in messages)
        {
            if (item == null) continue;
            if (channel == ChatChannel.Global && item.channel == ChatChannel.Global)
                result.Add(item);
            else if (channel == ChatChannel.Clan && item.channel == ChatChannel.Clan && clanId.Length > 0 && item.clanId == clanId)
                result.Add(item);
            else if (channel == ChatChannel.Private && item.channel == ChatChannel.Private &&
                (item.senderId == localPlayerId || item.recipientId == localPlayerId))
                result.Add(item);
        }
        return result;
    }

    public void SetClanSystem(ClanSystem system) { clanSystem = system; }

    private void Save()
    {
        if (IsNetworkManaged) return;
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(new SaveData { messages = messages }));
        PlayerPrefs.Save();
    }

    private void Load()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) return;
        try
        {
            SaveData data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
            messages.Clear();
            if (data != null && data.messages != null) messages.AddRange(data.messages);
            while (messages.Count > maxMessages) messages.RemoveAt(0);
        }
        catch (Exception e) { Debug.LogWarning("SURVIVAK: ошибка загрузки чата: " + e.Message); }
    }

    private static string Clean(string value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    private void OnApplicationPause(bool paused) { if (paused) Save(); }
    private void OnApplicationQuit() { Save(); }
}