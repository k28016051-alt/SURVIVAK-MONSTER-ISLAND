using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Локальная лента событий PvP. Для сетевой игры события должен присылать сервер.</summary>
public class PvPKillFeed : MonoBehaviour
{
    private static readonly Queue<string> Messages = new Queue<string>();
    private static PvPKillFeed instance;
    [SerializeField, Min(1)] private int visibleMessages = 5;
    [SerializeField, Min(1f)] private float messageLifetime = 8f;
    private readonly List<float> expiry = new List<float>();
    private Text label;
    private Text statsLabel;
    private PvPPlayerStats playerStats;

    private void Awake()
    {
        instance = this;
        playerStats = GetComponent<PvPPlayerStats>();
        BuildUI();
        Refresh();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public static void Report(string killer, string victim)
    {
        Messages.Enqueue((killer ?? "Игрок") + "  →  " + (victim ?? "Игрок"));
        while (Messages.Count > 20) Messages.Dequeue();
        if (instance != null) instance.Refresh();
    }

    private void Update()
    {
        bool changed = false;
        while (expiry.Count > 0 && Time.unscaledTime >= expiry[0])
        {
            expiry.RemoveAt(0);
            if (Messages.Count > 0) Messages.Dequeue();
            changed = true;
        }
        if (changed) Refresh();
    }

    private void BuildUI()
    {
        GameObject canvasObject = new GameObject("SURVIVAK_PvPKillFeed",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        GameObject textObject = new GameObject("KillFeedText", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(canvasObject.transform, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-24f, -24f);
        rect.sizeDelta = new Vector2(520f, 210f);
        label = textObject.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = 23;
        label.alignment = TextAnchor.UpperRight;
        label.color = Color.white;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;

        GameObject statsObject = new GameObject("PvPStatsText", typeof(RectTransform), typeof(Text));
        statsObject.transform.SetParent(canvasObject.transform, false);
        RectTransform statsRect = statsObject.GetComponent<RectTransform>();
        statsRect.anchorMin = new Vector2(1f, 1f);
        statsRect.anchorMax = new Vector2(1f, 1f);
        statsRect.pivot = new Vector2(1f, 1f);
        statsRect.anchoredPosition = new Vector2(-24f, -245f);
        statsRect.sizeDelta = new Vector2(520f, 42f);
        statsLabel = statsObject.GetComponent<Text>();
        statsLabel.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        statsLabel.fontSize = 20;
        statsLabel.alignment = TextAnchor.UpperRight;
        statsLabel.color = Color.white;
        statsLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        UpdateStats();
    }

    private void UpdateStats()
    {
        if (statsLabel == null) return;
        if (playerStats == null) playerStats = GetComponent<PvPPlayerStats>();
        if (playerStats == null) { statsLabel.text = "УБИЙСТВА 0  |  СМЕРТИ 0  |  K/D 0.00"; return; }
        statsLabel.text = "УБИЙСТВА " + playerStats.Kills +
            "  |  СМЕРТИ " + playerStats.Deaths +
            "  |  K/D " + playerStats.KDR.ToString("0.00");
    }

    private void Refresh()
    {
        UpdateStats();
        if (label == null) return;
        string[] lines = Messages.ToArray();
        int start = Mathf.Max(0, lines.Length - visibleMessages);
        label.text = string.Join("\n", lines, start, lines.Length - start);
        while (expiry.Count < Messages.Count) expiry.Add(Time.unscaledTime + messageLifetime);
        while (expiry.Count > Messages.Count) expiry.RemoveAt(expiry.Count - 1);
    }
}
