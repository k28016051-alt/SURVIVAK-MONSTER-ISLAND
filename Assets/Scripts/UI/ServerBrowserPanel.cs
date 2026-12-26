using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Мобильное окно выбора режима и сервера. Подключение пока отключено.</summary>
public class ServerBrowserPanel : MonoBehaviour
{
    private ServerBrowserManager manager;
    private GameObject panelRoot;
    private Transform listRoot;
    private Text statusText;
    private SurvivakServerMode? filter;
    private string selectedId = "";

    private void Start()
    {
        manager = GetComponent<ServerBrowserManager>();
        if (manager == null) manager = gameObject.AddComponent<ServerBrowserManager>();
        BuildUI();
        Refresh();
        panelRoot.SetActive(false);
    }

    public void TogglePanel()
    {
        if (panelRoot == null) return;
        bool show = !panelRoot.activeSelf;
        panelRoot.SetActive(show);
        if (show) Refresh();
    }

    public void OpenPanel()
    {
        if (panelRoot == null) return;
        panelRoot.SetActive(true);
        Refresh();
    }

    private void BuildUI()
    {
        GameObject canvasObject = new GameObject("SURVIVAK_ServerBrowser",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        panelRoot = MakePanel(canvasObject.transform, "ServerPanel",
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100, 760),
            new Color(0.025f, 0.06f, 0.08f, 0.96f));
        AddText(panelRoot.transform, "ВЫБОР СЕРВЕРА",
            new Vector2(0.5f, 1f), new Vector2(0, -55), new Vector2(1000, 70), 34);
        AddButton(panelRoot.transform, "ВСЕ", new Vector2(0.5f, 1f),
            new Vector2(-330, -135), new Vector2(190, 70), () => { filter = null; Refresh(); });
        AddButton(panelRoot.transform, "PvE", new Vector2(0.5f, 1f),
            new Vector2(-105, -135), new Vector2(190, 70), () => { filter = SurvivakServerMode.PvE; Refresh(); });
        AddButton(panelRoot.transform, "PvP", new Vector2(0.5f, 1f),
            new Vector2(120, -135), new Vector2(190, 70), () => { filter = SurvivakServerMode.PvP; Refresh(); });
        AddButton(panelRoot.transform, "ЗАКРЫТЬ", new Vector2(0.5f, 1f),
            new Vector2(370, -135), new Vector2(190, 70), () => panelRoot.SetActive(false));

        GameObject list = new GameObject("ServerList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        list.transform.SetParent(panelRoot.transform, false);
        RectTransform listRect = list.GetComponent<RectTransform>();
        listRect.anchorMin = new Vector2(0.08f, 0.22f);
        listRect.anchorMax = new Vector2(0.92f, 0.78f);
        listRect.offsetMin = Vector2.zero;
        listRect.offsetMax = Vector2.zero;
        VerticalLayoutGroup layout = list.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 12;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        listRoot = list.transform;

        statusText = AddText(panelRoot.transform, "",
            new Vector2(0.5f, 0f), new Vector2(0, 65), new Vector2(1000, 100), 22);
    }

    private void Refresh()
    {
        if (listRoot == null || manager == null) return;
        for (int i = listRoot.childCount - 1; i >= 0; i--)
            Destroy(listRoot.GetChild(i).gameObject);

        List<SurvivakServerEntry> entries = manager.GetServers(filter);
        foreach (SurvivakServerEntry entry in entries)
        {
            SurvivakServerEntry captured = entry;
            string mode = entry.mode == SurvivakServerMode.PvE ? "PvE" : "PvP";
            string caption = entry.serverName + "  |  " + mode + "  |  " +
                entry.region + "  |  до " + entry.maxPlayers + " игроков\n" +
                entry.description + "\n" +
                (manager.CanConnect(entry) ? "Сервер настроен" : "ОЖИДАЕТ ПОДКЛЮЧЕНИЯ");
            AddButton(listRoot, caption, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(900, 118), () => Select(captured));
        }

        statusText.text = "Выбран: " + (string.IsNullOrEmpty(selectedId) ? "нет" : selectedId) +
            "\nСписок демонстрационный. Онлайн, пинг и игроки не подделываются.";
    }

    private void Select(SurvivakServerEntry server)
    {
        if (!manager.SelectServer(server.id)) return;
        selectedId = server.id;
        if (manager.CanConnect(server))
            statusText.text = "Сервер настроен, но сетевой транспорт ещё не подключён к игре.";
        else
            statusText.text = "Выбран " + server.serverName +
                ". Подключение пока недоступно: адрес и сетевой backend не настроены.";
        Refresh();
    }

    private GameObject MakePanel(Transform parent, string name, Vector2 anchor,
        Vector2 position, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        return go;
    }

    private Text AddText(Transform parent, string value, Vector2 anchor,
        Vector2 position, Vector2 size, int fontSize)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = value;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private void AddButton(Transform parent, string caption, Vector2 anchor,
        Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        GameObject go = MakePanel(parent, "Button", anchor, position, size,
            new Color(0.08f, 0.23f, 0.29f, 0.96f));
        Button button = go.AddComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        if (parent == listRoot)
        {
            LayoutElement element = go.AddComponent<LayoutElement>();
            element.minHeight = size.y;
            element.preferredHeight = size.y;
        }
        button.onClick.AddListener(action);
        Text label = AddText(go.transform, caption, new Vector2(0.5f, 0.5f),
            Vector2.zero, size - new Vector2(18, 12), 21);
        label.raycastTarget = false;
    }
}
