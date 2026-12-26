using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Локальный прототип чата. Для сообщений между устройствами нужен сервер.</summary>
[DisallowMultipleComponent]
public class PlayerChatManager : MonoBehaviour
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

    public event Action OnChatChanged;
    public string LocalPlayerId => localPlayerId;
    public string LocalPlayerName => localPlayerName;
    public IReadOnlyList<ChatMessage> Messages => messages;

    private void Awake()
    {
        if (clanSystem == null) clanSystem = FindFirstObjectByType<ClanSystem>();
        Load();
    }

    public void ConfigureIdentity(string playerId, string playerName)
    {
        if (!string.IsNullOrWhiteSpace(playerId)) localPlayerId = playerId.Trim();
        if (!string.IsNullOrWhiteSpace(playerName)) localPlayerName = playerName.Trim();
    }

    public bool SendGlobal(string text, out string error)
    {
        return AddMessage(ChatChannel.Global, text, string.Empty, string.Empty, out error);
    }

    public bool SendClan(string text, out string error)
    {
        ClanSystem.Clan clan = clanSystem != null ? clanSystem.FindClanForPlayer(localPlayerId) : null;
        if (clan == null) { error = "Для кланового чата нужно состоять в клане."; return false; }
        return AddMessage(ChatChannel.Clan, text, string.Empty, clan.id, out error);
    }

    public bool SendPrivate(string recipientId, string text, out string error)
    {
        recipientId = Clean(recipientId);
        if (recipientId.Length == 0 || recipientId == localPlayerId)
        { error = "Укажи ID другого игрока."; return false; }
        return AddMessage(ChatChannel.Private, text, recipientId, string.Empty, out error);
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
        string clanId = string.Empty;
        if (channel == ChatChannel.Clan && clanSystem != null)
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