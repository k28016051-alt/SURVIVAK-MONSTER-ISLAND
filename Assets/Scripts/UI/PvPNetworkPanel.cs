using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using System.Text;

/// <summary>Мобильная панель прямого подключения к PvP-сессии.</summary>
public class PvPNetworkPanel : MonoBehaviour
{
    private GameObject panel;
    private InputField addressInput;
    private InputField portInput;
    private InputField authUrlInput;
    private InputField userInput;
    private InputField passwordInput;
    private Text status;
    private PvPNetworkSession session;

    [System.Serializable] private class AuthRequest { public string userName; public string password; public string displayName; }
    [System.Serializable] private class AuthResponse { public string token; public string accountId; public string displayName; public string error; }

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
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 980f));
        AddText(panel.transform, "ПОДКЛЮЧЕНИЕ К PVP", new Vector2(0.5f, 1f),
            new Vector2(0f, -55f), new Vector2(800f, 65f), 32);
        authUrlInput = AddInput(panel.transform, "HTTPS URL аккаунт-сервера", new Vector2(0.5f, 0.86f),
            Vector2.zero, new Vector2(700f, 65f));
        authUrlInput.text = "https://your-auth-domain.example";
        userInput = AddInput(panel.transform, "Логин (3–24 символа)", new Vector2(0.5f, 0.73f),
            Vector2.zero, new Vector2(700f, 65f));
        passwordInput = AddInput(panel.transform, "Пароль (минимум 10 символов)", new Vector2(0.5f, 0.60f),
            Vector2.zero, new Vector2(700f, 65f));
        passwordInput.contentType = InputField.ContentType.Password;
        addressInput = AddInput(panel.transform, "IP игрового сервера", new Vector2(0.5f, 0.47f),
            Vector2.zero, new Vector2(700f, 65f));
        portInput = AddInput(panel.transform, "Порт", new Vector2(0.5f, 0.34f),
            Vector2.zero, new Vector2(700f, 65f));
        portInput.text = "7777";

        AddButton(panel.transform, "ВОЙТИ И ПОДКЛЮЧИТЬСЯ", new Vector2(0.5f, 0.20f),
            Vector2.zero, new Vector2(700f, 65f), () => StartCoroutine(AuthAndConnect(false)));
        AddButton(panel.transform, "СОЗДАТЬ АККАУНТ", new Vector2(0.5f, 0.10f),
            Vector2.zero, new Vector2(700f, 65f), () => StartCoroutine(AuthAndConnect(true)));
        AddButton(panel.transform, "ПОДКЛЮЧИТЬСЯ (БЕЗ НОВОГО ВХОДА)", new Vector2(0.5f, 0.00f),
            Vector2.zero, new Vector2(700f, 65f), Connect);
        AddButton(panel.transform, "HOST (ТЕСТ)", new Vector2(0.5f, -0.10f),
            Vector2.zero, new Vector2(700f, 65f), StartHost);
        AddButton(panel.transform, "ОТКЛЮЧИТЬСЯ", new Vector2(0.5f, -0.20f),
            Vector2.zero, new Vector2(400f, 60f), Disconnect);
        status = AddText(panel.transform, "Сервер не выбран. Для подключения нужен реальный IP.",
            new Vector2(0.5f, 0f), new Vector2(0f, -420f), new Vector2(800f, 70f), 18);
    }


    private IEnumerator AuthAndConnect(bool register)
    {
        if (session == null) { SetStatus("Сетевая система не найдена."); yield break; }
        string baseUrl = authUrlInput != null ? authUrlInput.text.Trim().TrimEnd('/') : string.Empty;
        string username = userInput != null ? userInput.text.Trim() : string.Empty;
        string password = passwordInput != null ? passwordInput.text : string.Empty;
        if (!baseUrl.StartsWith("https://", System.StringComparison.OrdinalIgnoreCase))
        { SetStatus("Для входа нужен HTTPS адрес аккаунт-сервера."); yield break; }
        if (username.Length < 3 || password.Length < 10)
        { SetStatus("Проверь логин и пароль (не менее 10 символов)."); yield break; }
        if (!ushort.TryParse(portInput.text, out ushort port) || port == 0)
        { SetStatus("Неверный порт игрового сервера."); yield break; }

        AuthRequest request = new AuthRequest { userName = username, password = password, displayName = username };
        byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(request));
        string endpoint = baseUrl + (register ? "/auth/register" : "/auth/login");
        using (UnityWebRequest webRequest = new UnityWebRequest(endpoint, "POST"))
        {
            webRequest.uploadHandler = new UploadHandlerRaw(body);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");
            SetStatus(register ? "Создаём аккаунт..." : "Выполняем вход...");
            yield return webRequest.SendWebRequest();
            if (webRequest.result != UnityWebRequest.Result.Success)
            {
                SetStatus("Ошибка аккаунт-сервера: " + webRequest.responseCode);
                yield break;
            }
            AuthResponse response = JsonUtility.FromJson<AuthResponse>(webRequest.downloadHandler.text);
            if (response == null || string.IsNullOrWhiteSpace(response.token))
            { SetStatus("Сервер не выдал токен авторизации."); yield break; }
            session.SetAuthToken(response.token);
        }

        string ip = addressInput.text.Trim();
        if (string.IsNullOrEmpty(ip)) { SetStatus("Введи IP игрового сервера."); yield break; }
        session.SetServerAddress(ip);
        session.SetServerPort(port);
        SetStatus(session.Connect() ? "Аккаунт подтверждён. Подключение отправлено." :
            "Вход выполнен, но подключение не началось. Проверь настройки игрового сервера.");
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
