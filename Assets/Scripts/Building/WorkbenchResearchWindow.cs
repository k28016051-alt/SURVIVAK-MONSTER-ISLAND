using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(WorkbenchResearch))]
public class WorkbenchResearchWindow : MonoBehaviour
{
    [Header("Необязательно: назначь Canvas. Если пусто, окно создаст свой Canvas.")]
    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private bool createOpenButton = true;

    private WorkbenchResearch research;
    private GameObject window;
    private Text resourcesText;
    private Transform listRoot;
    private WorkbenchResearch.ResearchBranch selectedBranch;
    private readonly List<GameObject> generatedRows = new List<GameObject>();

    private void Awake()
    {
        research = GetComponent<WorkbenchResearch>();
        if (targetCanvas == null)
        {
            GameObject canvasObject = new GameObject("WorkbenchResearchCanvas");
            targetCanvas = canvasObject.AddComponent<Canvas>();
            targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasObject.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
            canvasObject.AddComponent<GraphicRaycaster>();
        }
        BuildWindow();
        window.SetActive(false);
        if (createOpenButton) CreateOpenButton();
    }

    public void ToggleWindow()
    {
        if (window == null) return;
        window.SetActive(!window.activeSelf);
        if (window.activeSelf) Refresh();
    }

    public void OpenWindow()
    {
        if (window == null) return;
        window.SetActive(true);
        Refresh();
    }

    public void CloseWindow()
    {
        if (window != null) window.SetActive(false);
    }

    private void BuildWindow()
    {
        window = CreatePanel("ResearchWindow", targetCanvas.transform, new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(1050, 780), new Color(0.075f, 0.09f, 0.1f, 0.97f));

        CreateText("ЗАВОДСКОЙ ВЕРСТАК — ИЗУЧЕНИЕ", window.transform, 30, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(900, 65), new Vector2(0, -42));

        resourcesText = CreateText("", window.transform, 22, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(900, 45), new Vector2(0, -100));

        CreateButton("ОРУЖИЕ", window.transform, new Vector2(0.25f, 1f), new Vector2(0.5f, 1f),
            new Vector2(300, 55), new Vector2(0, -155), () => { selectedBranch = WorkbenchResearch.ResearchBranch.Weapons; Refresh(); });
        CreateButton("ИНСТРУМЕНТЫ", window.transform, new Vector2(0.5f, 1f), new Vector2(1f, 1f),
            new Vector2(300, 55), new Vector2(0, -155), () => { selectedBranch = WorkbenchResearch.ResearchBranch.Tools; Refresh(); });
        CreateButton("ЗАКРЫТЬ", window.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(130, 48), new Vector2(-85, -35), CloseWindow);

        GameObject list = CreatePanel("ResearchList", window.transform, new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f), new Vector2(930, 500), new Color(0.12f, 0.14f, 0.15f, 1f));
        list.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 25);
        listRoot = list.transform;
        VerticalLayoutGroup layout = list.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 18, 18);
        layout.spacing = 12;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        list.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private void Refresh()
    {
        if (research == null || listRoot == null) return;
        resourcesText.text = "СКРАП: " + (research.PlayerInventory != null ? research.PlayerInventory.Scrap : 0) +
            "     ДЕРЕВО: " + (research.PlayerInventory != null ? research.PlayerInventory.Wood : 0);

        foreach (GameObject row in generatedRows) Destroy(row);
        generatedRows.Clear();

        int tier = 0;
        foreach (WorkbenchResearch.ResearchRecipe recipe in research.Recipes)
        {
            if (recipe == null || recipe.branch != selectedBranch) continue;
            tier++;
            bool unlocked = research.IsUnlocked(recipe.itemId);
            bool available = research.IsAvailable(recipe);
            string state = research.GetStatus(recipe);
            string label = tier + ". " + recipe.displayName +
                "\nЦена: " + recipe.scrapCost + " скрапа + " + recipe.woodCost + " дерева" +
                "\n" + state;

            GameObject row = CreateButton(label, listRoot, Vector2.zero, Vector2.one,
                new Vector2(850, 105), Vector2.zero,
                () =>
                {
                    if (research.Research(recipe.itemId)) Refresh();
                    else Debug.Log(research.GetStatus(recipe));
                });
            row.GetComponent<Button>().interactable = !unlocked && available && research.HasResources(recipe);
            generatedRows.Add(row);
        }
    }

    private void CreateOpenButton()
    {
        CreateButton("ИЗУЧЕНИЕ", targetCanvas.transform, new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(220, 70), new Vector2(-130, 65), ToggleWindow);
    }

    private GameObject CreatePanel(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 size, Color color)
    {
        GameObject panel = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
        rect.sizeDelta = size; rect.anchoredPosition = Vector2.zero;
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    private GameObject CreateButton(string label, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 size, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = new GameObject("Button_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
        rect.sizeDelta = size; rect.anchoredPosition = position;
        buttonObject.GetComponent<Image>().color = new Color(0.22f, 0.31f, 0.34f, 1f);
        buttonObject.GetComponent<Button>().onClick.AddListener(action);
        Text text = CreateText(label, buttonObject.transform, 20, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return buttonObject;
    }

    private Text CreateText(string value, Transform parent, int fontSize, TextAnchor alignment,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 position)
    {
        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
        rect.sizeDelta = size; rect.anchoredPosition = position;
        Text text = textObject.GetComponent<Text>();
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        return text;
    }
}