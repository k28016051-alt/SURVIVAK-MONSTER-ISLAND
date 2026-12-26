using UnityEngine;
using UnityEngine.UI;

/// <summary>Мобильная панель прямого подключения к PvP-сессии.</summary>
public class PvPNetworkPanel : MonoBehaviour
{
    private GameObject panel;
    private InputField addressInput;
    private InputField portInput;
    private Text status;
    private PvPNetworkSession session;

    private void Start()
    {
        session = FindFirstObjectByType<PvPNetworkSession>();
        Build();
        panel.SetActive(false);
    }

    private void Build()
    {
        GameObject canvasObject = new GameObject("SURVIVAK_NetworkPanel",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject open = Make(canvasObject.transform, "NETWORK_BUTTON",
            new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(230f, 72f));
        AddLabel(open.transform, "СЕТЬ", 24);
        open.AddComponent<Button>().onClick.AddListener(() => panel.SetActive(!panel.activeSelf));

        panel = Make(canvasObject.transform, "NETWORK_WINDOW",
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 650f));
        AddText(panel.transform, "ПОДКЛЮЧЕНИЕ К PVP", new Vector2(0.5f, 1f),
            new Vector2(0f, -55f), new Vector2(800f, 65f), 32);
        addressInput = AddInput(panel.transform, "IP сервера (например 123.45.67.89)",
            new Vector2(0.5f, 0.68f), new Vector2(0f, 0f), new Vector2(700f, 75f));
        portInput = AddInput(panel.transform, "Порт (7777)",
            new Vector2(0.5f, 0.53f), new Vector2(0f, 0f), new Vector2(700f, 75f));
        portInput.text = "7777";

        AddButton(panel.transform, "ПОДКЛЮЧИТЬСЯ", new Vector2(0.5f, 0.37f),
            new Vector2(0f, 0f), new Vector2(500f, 75f), Connect);
        AddButton(panel.transform, "СОЗДАТЬ ХОСТ НА ЭТОМ УСТРОЙСТВЕ",
            new Vector2(0.5f, 0.23f), Vector2.zero, new Vector2(700f, 75f), StartHost);
        AddButton(panel.transform, "ОТКЛЮЧИТЬСЯ", new Vector2(0.5f, 0.09f),
            Vector2.zero, new Vector2(300f, 65f), Disconnect);
        status = AddText(panel.transform, "Сервер не выбран. Для подключения нужен реальный IP.",
            new Vector2(0.5f, 0f), new Vector2(0f, 65f), new Vector2(800f, 90f), 20);
    }

    private void Connect()
    {
        if (session == null) { SetStatus("В сцене не найден PvPNetworkSession."); return; }
        string ip = addressInput.text.Trim();
        if (string.IsNullOrEmpty(ip)) { SetStatus("Введи IP-адрес действующего сервера."); return; }
        if (!ushort.TryParse(portInput.text, out ushort port) || port == 0)
        { SetStatus("Порт должен быть числом от 1 до 65535."); return; }
        session.SetServerAddress(ip);
        session.SetServerPort(port);
        SetStatus(session.Connect() ? "Запрос на подключение отправлен." : "Не удалось начать подключение. Проверь Player Prefab.");
    }

    private void StartHost()
    {
        if (session == null) { SetStatus("В сцене не найден PvPNetworkSession."); return; }
        if (!ushort.TryParse(portInput.text, out ushort port) || port == 0)
        { SetStatus("Порт должен быть числом от 1 до 65535."); return; }
        session.SetServerPort(port);
        SetStatus(session.StartHost() ? "Хост запущен локально. Для доступа извне нужен открытый UDP-порт." :
            "Не удалось запустить хост. Проверь Player Prefab.");
    }

    private void Disconnect()
    {
        if (session == null) { SetStatus("Сетевая система не найдена."); return; }
        session.Disconnect();
        SetStatus("Отключение запрошено.");
    }

    private void SetStatus(string value)
    {
        if (status != null) status.text = value;
        Debug.Log("[SURVIVAK NETWORK UI] " + value);
    }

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

    private Text AddText(Transform parent, string value, Vector2 anchor, Vector2 position, Vector2 size, int fontSize)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text t = go.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        t.fontSize = fontSize;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = Color.white;
        t.text = value;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    private void AddLabel(Transform parent, string value, int size)
    {
        Text t = AddText(parent, value, new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(220f, 65f), size);
        t.raycastTarget = false;
    }

    private InputField AddInput(Transform parent, string placeholder, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject go = Make(parent, "Input", anchor, position, size);
        InputField input = go.AddComponent<InputField>();
        Text text = AddText(go.transform, "", new Vector2(0f, 0.5f),
            new Vector2(0f, 0f), size - new Vector2(30f, 12f), 25);
        text.alignment = TextAnchor.MiddleLeft;
        input.textComponent = text;
        Text hint = AddText(go.transform, placeholder, new Vector2(0f, 0.5f),
            new Vector2(0f, 0f), size - new Vector2(30f, 12f), 22);
        hint.alignment = TextAnchor.MiddleLeft;
        hint.color = new Color(0.75f, 0.8f, 0.82f, 0.8f);
        input.placeholder = hint;
        input.targetGraphic = go.GetComponent<Image>();
        input.lineType = InputField.LineType.SingleLine;
        return input;
    }

    private void AddButton(Transform parent, string caption, Vector2 anchor, Vector2 position,
        Vector2 size, UnityEngine.Events.UnityAction action)
    {
        GameObject go = Make(parent, "Button", anchor, position, size);
        Button button = go.AddComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        button.onClick.AddListener(action);
        Text label = AddText(go.transform, caption, new Vector2(0.5f, 0.5f),
            Vector2.zero, size - new Vector2(16f, 10f), 22);
        label.raycastTarget = false;
    }
}
