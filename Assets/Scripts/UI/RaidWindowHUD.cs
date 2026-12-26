using System;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class RaidWindowHUD : MonoBehaviour
{
    [SerializeField] private bool createCanvasAutomatically = true;
    [SerializeField] private Vector2 panelOffset = new Vector2(-24f, -24f);
    [SerializeField] private float refreshInterval = 1f;
    private Text statusText;
    private float refreshTimer;
    private TerritoryCupboard currentCupboard;

    private void Start()
    {
        if (createCanvasAutomatically) CreateInterface();
        RefreshStatus();
    }

    private void Update()
    {
        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer < Mathf.Max(0.25f, refreshInterval)) return;
        refreshTimer = 0f;
        RefreshStatus();
    }

    private void CreateInterface()
    {
        GameObject canvasObject = new GameObject("SURVIVAK_RaidHUD",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject("RaidStatus", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasObject.transform, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = panelOffset;
        rect.sizeDelta = new Vector2(440f, 82f);
        panel.GetComponent<Image>().color = new Color(0.035f, 0.045f, 0.06f, 0.82f);

        GameObject label = new GameObject("RaidText", typeof(RectTransform), typeof(Text));
        label.transform.SetParent(panel.transform, false);
        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(10f, 5f);
        labelRect.offsetMax = new Vector2(-10f, -5f);
        statusText = label.GetComponent<Text>();
        statusText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        statusText.fontSize = 20;
        statusText.fontStyle = FontStyle.Bold;
        statusText.alignment = TextAnchor.MiddleCenter;
        statusText.color = Color.white;
        statusText.raycastTarget = false;
    }

    private void RefreshStatus()
    {
        if (statusText == null) return;
        if (currentCupboard == null ||
            Vector3.Distance(transform.position, currentCupboard.transform.position) > currentCupboard.ProtectionRadius)
            currentCupboard = FindProtectedCupboard();

        if (currentCupboard == null)
        {
            statusText.text = "ТЕРРИТОРИЯ НЕ ЗАЩИЩЕНА";
            statusText.color = new Color(1f, 0.72f, 0.35f);
            return;
        }

        bool raidOpen = currentCupboard.IsRaidAllowedAt(transform.position);
        DateTime utc = DateTime.UtcNow;
        DateTime nextChange = GetNextChangeUtc(utc, currentCupboard.RaidStartUtcHour,
            currentCupboard.RaidDurationHours);
        string countdown = FormatRemaining(nextChange - utc);

        if (raidOpen)
        {
            statusText.text = "РЕЙДЫ ОТКРЫТЫ  •  МСК 08:00–23:00\nДо закрытия: " + countdown;
            statusText.color = new Color(1f, 0.48f, 0.35f);
        }
        else
        {
            statusText.text = "БАЗА ЗАЩИЩЕНА  •  МСК 23:00–08:00\nДо открытия: " + countdown;
            statusText.color = new Color(0.45f, 0.9f, 0.65f);
        }
    }

    private TerritoryCupboard FindProtectedCupboard()
    {
        TerritoryCupboard[] cupboards = FindObjectsByType<TerritoryCupboard>(FindObjectsSortMode.None);
        TerritoryCupboard nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (TerritoryCupboard cupboard in cupboards)
        {
            if (cupboard == null) continue;
            float distance = Vector3.Distance(transform.position, cupboard.transform.position);
            if (distance <= cupboard.ProtectionRadius && distance < nearestDistance)
            {
                nearest = cupboard;
                nearestDistance = distance;
            }
        }
        return nearest;
    }

    private DateTime GetNextChangeUtc(DateTime now, int startHour, int durationHours)
    {
        int start = Mathf.Clamp(startHour, 0, 23);
        int duration = Mathf.Clamp(durationHours, 1, 24);
        if (duration == 24) return now.AddDays(1);
        DateTime todayStart = new DateTime(now.Year, now.Month, now.Day, start, 0, 0, DateTimeKind.Utc);
        DateTime todayEnd = todayStart.AddHours(duration);
        if (now < todayStart) return todayStart;
        if (now < todayEnd) return todayEnd;
        return todayStart.AddDays(1);
    }

    private string FormatRemaining(TimeSpan time)
    {
        if (time < TimeSpan.Zero) time = TimeSpan.Zero;
        return ((int)time.TotalHours).ToString("00") + ":" +
            time.Minutes.ToString("00") + ":" + time.Seconds.ToString("00");
    }
}