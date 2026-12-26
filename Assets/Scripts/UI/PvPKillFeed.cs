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

    private void Awake()
    {
        instance = this;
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
    }

    private void Refresh()
    {
        if (label == null) return;
        string[] lines = Messages.ToArray();
        int start = Mathf.Max(0, lines.Length - visibleMessages);
        label.text = string.Join("\n", lines, start, lines.Length - start);
        while (expiry.Count < Messages.Count) expiry.Add(Time.unscaledTime + messageLifetime);
        while (expiry.Count > Messages.Count) expiry.RemoveAt(expiry.Count - 1);
    }
}
