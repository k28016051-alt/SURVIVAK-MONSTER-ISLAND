using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Минимальная мобильная панель серверных клановых команд.</summary>
[RequireComponent(typeof(NetworkObject))]
public class NetworkClanPanel : NetworkBehaviour
{
    private GameObject panel;
    private InputField clanNameInput;
    private Text status;
    private NetworkClanCommands commands;
    private PvPPlayerIdentity identity;

    public override void OnNetworkSpawn()
    {
        if (IsOwner) Build();
    }

    private void Build()
    {
        commands = GetComponent<NetworkClanCommands>();
        identity = GetComponent<PvPPlayerIdentity>();
        if (commands == null) return;

        GameObject canvasObject = new GameObject("SURVIVAK_ClanCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 155;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject toggle = Make(canvasObject.transform, "CLAN_TOGGLE",
            new Vector2(0f, 0.5f), new Vector2(130f, 80f), new Vector2(220f, 70f));
        AddLabel(toggle.transform, "КЛАН", 24);
        toggle.AddComponent<Button>().onClick.AddListener(() => panel.SetActive(!panel.activeSelf));

        panel = Make(canvasObject.transform, "CLAN_PANEL", new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(620f, 820f));
        AddLabelAt(panel.transform, "КЛАНОВОЕ УПРАВЛЕНИЕ", new Vector2(0f, 350f), new Vector2(560f, 55f), 27);
        clanNameInput = AddInput(panel.transform, "Название клана (3–20 символов)",
            new Vector2(0f, 275f), new Vector2(540f, 65f));
        AddButton(panel.transform, "СОЗДАТЬ КЛАН", new Vector2(0f, 185f), () =>
        {
            commands.RequestCreate(clanNameInput.text);
            SetStatus("Запрос на создание отправлен серверу.");
        });
        AddButton(panel.transform, "ПРИНЯТЬ ПРИГЛАШЕНИЕ", new Vector2(0f, 105f), () =>
        {
            commands.RequestAcceptFirstInvite();
            SetStatus("Проверяем приглашения на сервере.");
        });
        AddButton(panel.transform, "ПРИГЛАСИТЬ БЛИЖАЙШЕГО", new Vector2(0f, 25f), () => SendNearest(0));
        AddButton(panel.transform, "ПОВЫСИТЬ БЛИЖАЙШЕГО", new Vector2(0f, -55f), () => SendNearest(1));
        AddButton(panel.transform, "ИСКЛЮЧИТЬ БЛИЖАЙШЕГО", new Vector2(0f, -135f), () => SendNearest(2));
        AddButton(panel.transform, "ПЕРЕДАТЬ ЛИДЕРСТВО", new Vector2(0f, -215f), () => SendNearest(3));
        AddButton(panel.transform, "ПОКИНУТЬ КЛАН", new Vector2(0f, -295f), () =>
        {
            commands.RequestLeave();
            SetStatus("Запрос на выход отправлен серверу.");
        });
        status = AddLabelAt(panel.transform, "Сервер проверяет все права и роли.",
            new Vector2(0f, -365f), new Vector2(560f, 55f), 18);
        panel.SetActive(false);
    }

    private void SendNearest(int operation)
    {
        PvPPlayerIdentity[] players = FindObjectsByType<PvPPlayerIdentity>(FindObjectsSortMode.None);
        PvPPlayerIdentity nearest = null;
        float best = 12f;
        foreach (PvPPlayerIdentity candidate in players)
        {
            if (candidate == null || candidate == identity) continue;
            float distance = Vector3.Distance(transform.position, candidate.transform.position);
            if (distance < best) { best = distance; nearest = candidate; }
        }
        NetworkObject target = nearest != null ? nearest.GetComponent<NetworkObject>() : null;
        if (target == null)
        {
            SetStatus("Рядом нет другого игрока.");
            return;
        }
        if (operation == 0) commands.RequestInvite(target);
        else if (operation == 1) commands.RequestPromote(target);
        else if (operation == 2) commands.RequestKick(target);
        else commands.RequestTransferLeadership(target);
        SetStatus("Команда отправлена серверу. Проверь роль и права.");
    }

    private void SetStatus(string value) { if (status != null) status.text = value; }

    private GameObject Make(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(0.025f, 0.09f, 0.12f, 0.96f);
        return go;
    }

    private Text AddLabelAt(Transform parent, string value, Vector2 position, Vector2 size, int fontSize)
    {
        GameObject go = new GameObject("Label", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text label = go.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = fontSize;
        label.color = Color.white;
        label.alignment = TextAnchor.MiddleCenter;
        label.text = value;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        return label;
    }

    private void AddLabel(Transform parent, string value, int size) =>
        AddLabelAt(parent, value, Vector2.zero, new Vector2(210f, 60f), size);

    private InputField AddInput(Transform parent, string placeholder, Vector2 position, Vector2 size)
    {
        GameObject go = Make(parent, "Input", new Vector2(0.5f, 0.5f), position, size);
        InputField input = go.AddComponent<InputField>();
        Text text = AddLabelAt(go.transform, "", Vector2.zero, size - new Vector2(20f, 10f), 22);
        text.alignment = TextAnchor.MiddleLeft;
        input.textComponent = text;
        Text hint = AddLabelAt(go.transform, placeholder, Vector2.zero, size - new Vector2(20f, 10f), 20);
        hint.color = new Color(0.75f, 0.8f, 0.82f, 0.8f);
        input.placeholder = hint;
        input.targetGraphic = go.GetComponent<Image>();
        return input;
    }

    private void AddButton(Transform parent, string caption, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        GameObject go = Make(parent, "Button", new Vector2(0.5f, 0.5f), position, new Vector2(540f, 65f));
        Button button = go.AddComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        button.onClick.AddListener(action);
        AddLabelAt(go.transform, caption, Vector2.zero, new Vector2(520f, 55f), 20);
    }
}
