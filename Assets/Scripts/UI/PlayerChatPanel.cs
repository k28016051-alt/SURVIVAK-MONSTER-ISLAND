using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Мобильная панель общего, кланового и личного чата.</summary>
[DisallowMultipleComponent]
public class PlayerChatPanel : MonoBehaviour
{
    [SerializeField] private PlayerChatManager chat;
    [SerializeField] private bool createCanvasAutomatically = true;
    private GameObject panel;
    private GameObject canvasObject;
    private Text historyText;
    private InputField messageInput;
    private InputField recipientInput;
    private Text channelTitle;
    private PlayerChatManager.ChatChannel channel;

    private void Awake()
    {
        if (chat == null) chat = GetComponent<PlayerChatManager>();
    }

    private void Start()
    {
        Unity.Netcode.NetworkObject networkObject = GetComponent<Unity.Netcode.NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned && !networkObject.IsOwner) return;
        if (createCanvasAutomatically) BuildPanel();
        if (chat != null) chat.OnChatChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (chat != null) chat.OnChatChanged -= Refresh;
    }

    private void Update()
    {
        if (GetComponent<Unity.Netcode.NetworkObject>() == null && Unity.Netcode.NetworkManager.Singleton != null &&
            Unity.Netcode.NetworkManager.Singleton.IsClient && canvasObject != null) canvasObject.SetActive(false);
    }

    public void TogglePanel()
    {
        Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
        if (GetComponent<Unity.Netcode.NetworkObject>() == null && manager != null && manager.IsClient &&
            manager.LocalClient != null && manager.LocalClient.PlayerObject != null)
        {
            PlayerChatPanel local = manager.LocalClient.PlayerObject.GetComponent<PlayerChatPanel>();
            if (local != null && local != this) { local.TogglePanel(); return; }
        }
        if (panel != null) panel.SetActive(!panel.activeSelf);
        Refresh();
    }

    private void BuildPanel()
    {
        canvasObject = new GameObject("SURVIVAK_ChatCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 115;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        panel = new GameObject("ChatPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(900, 650);
        panel.GetComponent<Image>().color = new Color(0.025f, 0.04f, 0.055f, 0.97f);

        channelTitle = MakeText(panel.transform, "ОБЩИЙ ЧАТ", 25, new Vector2(0, 285), new Vector2(820, 45));
        historyText = MakeText(panel.transform, "Сообщений пока нет.", 17, new Vector2(0, 65), new Vector2(820, 370));
        historyText.alignment = TextAnchor.UpperLeft;
        historyText.horizontalOverflow = HorizontalWrapMode.Wrap;
        historyText.verticalOverflow = VerticalWrapMode.Truncate;

        MakeButton(panel.transform, "ОБЩИЙ", new Vector2(-270, 230), () => SetChannel(PlayerChatManager.ChatChannel.Global));
        MakeButton(panel.transform, "КЛАН", new Vector2(0, 230), () => SetChannel(PlayerChatManager.ChatChannel.Clan));
        MakeButton(panel.transform, "ЛИЧНЫЙ", new Vector2(270, 230), () => SetChannel(PlayerChatManager.ChatChannel.Private));

        recipientInput = MakeInput(panel.transform, "ID получателя (для личного чата)", new Vector2(0, -180), new Vector2(800, 48));
        messageInput = MakeInput(panel.transform, "Сообщение (до 240 символов)", new Vector2(0, -238), new Vector2(800, 52));
        MakeButton(panel.transform, "ОТПРАВИТЬ", new Vector2(-205, -292), SendMessage);
        MakeButton(panel.transform, "ОБНОВИТЬ", new Vector2(0, -292), Refresh);
        MakeButton(panel.transform, "ЗАКРЫТЬ", new Vector2(205, -292), TogglePanel);
        panel.SetActive(false);
    }

    private Text MakeText(Transform parent, string value, int size, Vector2 position, Vector2 dimensions)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.text = value;
        return text;
    }

    private InputField MakeInput(Transform parent, string placeholder, Vector2 position, Vector2 size)
    {
        GameObject root = new GameObject("Input_" + placeholder, typeof(RectTransform), typeof(Image), typeof(InputField));
        root.transform.SetParent(parent, false);
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        root.GetComponent<Image>().color = new Color(0.12f, 0.16f, 0.2f, 1f);

        Text value = MakeText(root.transform, "", 18, Vector2.zero, size - new Vector2(20, 8));
        value.alignment = TextAnchor.MiddleLeft;
        InputField field = root.GetComponent<InputField>();
        field.textComponent = value;
        field.targetGraphic = root.GetComponent<Image>();
        field.characterLimit = placeholder.StartsWith("ID") ? 64 : 240;

        Text hint = MakeText(root.transform, placeholder, 16, Vector2.zero, size - new Vector2(20, 8));
        hint.alignment = TextAnchor.MiddleLeft;
        hint.color = new Color(0.7f, 0.75f, 0.8f, 0.8f);
        field.placeholder = hint;
        return field;
    }

    private void MakeButton(Transform parent, string caption, Vector2 position, Action action)
    {
        GameObject go = new GameObject("Button_" + caption, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(240, 52);
        go.GetComponent<Image>().color = new Color(0.1f, 0.24f, 0.31f, 1f);
        Button button = go.GetComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        button.onClick.AddListener(() => action());
        Text label = MakeText(go.transform, caption, 17, Vector2.zero, new Vector2(230, 46));
        label.raycastTarget = false;
    }

    private void SetChannel(PlayerChatManager.ChatChannel next)
    {
        channel = next;
        Refresh();
    }

    private void SendMessage()
    {
        if (chat == null || messageInput == null) return;
        string error;
        bool sent;
        if (channel == PlayerChatManager.ChatChannel.Global)
            sent = chat.SendGlobal(messageInput.text, out error);
        else if (channel == PlayerChatManager.ChatChannel.Clan)
            sent = chat.SendClan(messageInput.text, out error);
        else
            sent = chat.SendPrivate(recipientInput != null ? recipientInput.text : "", messageInput.text, out error);

        if (sent) messageInput.text = string.Empty;
        else Debug.LogWarning("SURVIVAK чат: " + error);
        Refresh();
    }

    private void Refresh()
    {
        if (chat == null || historyText == null) return;
        channelTitle.text = channel == PlayerChatManager.ChatChannel.Global ? "ОБЩИЙ ЧАТ" :
            channel == PlayerChatManager.ChatChannel.Clan ? "КЛАНОВЫЙ ЧАТ" : "ЛИЧНЫЕ СООБЩЕНИЯ";
        List<PlayerChatManager.ChatMessage> visible = chat.GetVisibleMessages(channel);
        if (visible.Count == 0) { historyText.text = "Сообщений пока нет."; return; }
        int first = Math.Max(0, visible.Count - 14);
        System.Text.StringBuilder builder = new System.Text.StringBuilder();
        for (int i = first; i < visible.Count; i++)
        {
            PlayerChatManager.ChatMessage item = visible[i];
            DateTime time;
            try { time = new DateTime(item.utcTicks, DateTimeKind.Utc).AddHours(3); }
            catch { time = DateTime.UtcNow.AddHours(3); }
            string target = item.channel == PlayerChatManager.ChatChannel.Private
                ? (item.senderId == chat.LocalPlayerId ? " → " + item.recipientId : " ← " + item.senderName)
                : "";
            builder.Append('[').Append(time.ToString("HH:mm")).Append("] ")
                .Append(item.senderName).Append(target).Append(": ").Append(item.message).Append('\n');
        }
        historyText.text = builder.ToString();
    }
}