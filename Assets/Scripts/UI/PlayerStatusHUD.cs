using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Автоматически создаёт мобильный интерфейс здоровья, голода и жажды.
/// Добавь компонент на объект игрока. При желании назначь готовый Canvas и элементы в Inspector.
/// </summary>
public class PlayerStatusHUD : MonoBehaviour
{
    [Header("Источники показателей")]
    [SerializeField] private Health health;
    [SerializeField] private SurvivalNeeds needs;
    [SerializeField] private OxygenSystem oxygen;

    [Header("Внешний вид")]
    [SerializeField] private bool createCanvasIfMissing = true;
    [SerializeField] private Vector2 panelOffset = new Vector2(18f, -18f);
    [SerializeField] private Vector2 barSize = new Vector2(230f, 24f);
    [SerializeField, Range(0.5f, 2f)] private float uiScale = 1f;

    [Header("Цвета")]
    [SerializeField] private Color healthColor = new Color(0.82f, 0.16f, 0.14f);
    [SerializeField] private Color hungerColor = new Color(0.92f, 0.58f, 0.16f);
    [SerializeField] private Color thirstColor = new Color(0.16f, 0.55f, 0.9f);

    private Image healthFill, hungerFill, thirstFill, oxygenFill;
    private Text healthText, hungerText, thirstText, oxygenText;
    private Canvas canvas;
    private float refreshTimer;

    private void Awake()
    {
        if (health == null) health = GetComponent<Health>();
        if (needs == null) needs = GetComponent<SurvivalNeeds>();
        if (oxygen == null) oxygen = GetComponent<OxygenSystem>();
        CreateInterface();
        Refresh();
    }

    private void Update()
    {
        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer < 0.1f) return;
        refreshTimer = 0f;
        Refresh();
    }

    private void CreateInterface()
    {
        if (!createCanvasIfMissing) return;

        GameObject canvasObject = new GameObject("SURVIVAK_PlayerStatusCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject("StatusPanel", typeof(RectTransform));
        panel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0, 1);
        panelRect.anchorMax = new Vector2(0, 1);
        panelRect.pivot = new Vector2(0, 1);
        panelRect.anchoredPosition = panelOffset;
        panelRect.sizeDelta = new Vector2(barSize.x, barSize.y * 4f + 27f);
        panelRect.localScale = Vector3.one * uiScale;

        healthFill = CreateBar(panel.transform, "Здоровье", 0, healthColor, out healthText);
        hungerFill = CreateBar(panel.transform, "Голод", 1, hungerColor, out hungerText);
        thirstFill = CreateBar(panel.transform, "Жажда", 2, thirstColor, out thirstText);
        oxygenFill = CreateBar(panel.transform, "Кислород", 3, new Color(0.25f, 0.8f, 0.95f), out oxygenText);
    }

    private Image CreateBar(Transform parent, string label, int index, Color color, out Text valueText)
    {
        GameObject root = new GameObject(label, typeof(RectTransform), typeof(Image));
        root.transform.SetParent(parent, false);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0, 1);
        rootRect.anchorMax = new Vector2(0, 1);
        rootRect.pivot = new Vector2(0, 1);
        rootRect.anchoredPosition = new Vector2(0, -index * (barSize.y + 9f));
        rootRect.sizeDelta = barSize;

        Image background = root.GetComponent<Image>();
        background.color = new Color(0.04f, 0.05f, 0.07f, 0.78f);

        GameObject fillObject = new GameObject("Заполнение", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(root.transform, false);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2, 2);
        fillRect.offsetMax = new Vector2(-2, -2);
        Image fill = fillObject.GetComponent<Image>();
        fill.color = color;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;

        GameObject textObject = new GameObject("Подпись", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(root.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(8, 0);
        textRect.offsetMax = new Vector2(-6, 0);
        valueText = textObject.GetComponent<Text>();
        valueText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        valueText.fontSize = 16;
        valueText.alignment = TextAnchor.MiddleLeft;
        valueText.color = Color.white;
        valueText.fontStyle = FontStyle.Bold;
        valueText.text = label;
        valueText.raycastTarget = false;
        return fill;
    }

    private void Refresh()
    {
        if (healthFill != null)
        {
            float value = health != null ? Mathf.Clamp01(health.CurrentHealth / Mathf.Max(1f, health.MaxHealth)) : 1f;
            healthFill.fillAmount = value;
            healthText.text = health != null ? $"ЗДОРОВЬЕ  {Mathf.CeilToInt(health.CurrentHealth)}" : "ЗДОРОВЬЕ";
        }

        if (needs != null)
        {
            if (hungerFill != null) hungerFill.fillAmount = Mathf.Clamp01(needs.Hunger / 100f);
            if (thirstFill != null) thirstFill.fillAmount = Mathf.Clamp01(needs.Thirst / 100f);
            if (hungerText != null) hungerText.text = $"ГОЛОД  {Mathf.CeilToInt(needs.Hunger)}";
            if (thirstText != null) thirstText.text = $"ЖАЖДА  {Mathf.CeilToInt(needs.Thirst)}";
        }

        if (oxygenFill != null)
        {
            float value = oxygen != null ? Mathf.Clamp01(oxygen.CurrentOxygen / Mathf.Max(1f, oxygen.MaxOxygen)) : 1f;
            oxygenFill.fillAmount = value;
            if (oxygenText != null) oxygenText.text = oxygen != null ? $"КИСЛОРОД  {Mathf.CeilToInt(oxygen.CurrentOxygen)}" : "КИСЛОРОД";
        }
    }
}