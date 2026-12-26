using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    [SerializeField] private Light sun;
    [SerializeField, Min(1f)] private float fullDaySeconds = 900f;
    [SerializeField, Range(0f, 1f)] private float startingTime = 0.25f;
    [SerializeField] private Gradient ambientColor;
    [SerializeField] private AnimationCurve sunIntensity = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private bool runCycle = true;

    public float TimeOfDay { get; private set; }

    private void Start() { TimeOfDay = startingTime; ApplyLighting(); }

    private void Update()
    {
        if (!runCycle) return;
        TimeOfDay = Mathf.Repeat(TimeOfDay + Time.deltaTime / fullDaySeconds, 1f);
        ApplyLighting();
    }

    public void SetTimeOfDay(float normalizedTime)
    {
        TimeOfDay = Mathf.Repeat(normalizedTime, 1f);
        ApplyLighting();
    }

    private void ApplyLighting()
    {
        float sunAngle = TimeOfDay * 360f - 90f;
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(sunAngle, 170f, 0f);
            float daylight = Mathf.Clamp01(Mathf.Sin(TimeOfDay * Mathf.PI * 2f - Mathf.PI * 0.5f) * 0.5f + 0.5f);
            sun.intensity = sunIntensity.Evaluate(daylight);
            sun.enabled = daylight > 0.015f;
        }

        if (ambientColor != null)
            RenderSettings.ambientLight = ambientColor.Evaluate(TimeOfDay);
    }
}