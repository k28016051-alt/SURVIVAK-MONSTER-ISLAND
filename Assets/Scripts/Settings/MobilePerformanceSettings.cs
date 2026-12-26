using UnityEngine;

/// <summary>Базовые пресеты производительности для Android.</summary>
[DisallowMultipleComponent]
public class MobilePerformanceSettings : MonoBehaviour
{
    public enum PerformanceMode { BatterySaver, Balanced, Performance }

    [SerializeField] private PerformanceMode startupMode = PerformanceMode.Balanced;
    [SerializeField] private bool loadSavedMode = true;
    [SerializeField] private bool saveModeChanges = true;

    private const string ModeKey = "SURVIVAK_MOBILE_PERFORMANCE_MODE";

    public PerformanceMode CurrentMode { get; private set; }

    private void Awake()
    {
        CurrentMode = startupMode;
        if (loadSavedMode && PlayerPrefs.HasKey(ModeKey))
            CurrentMode = (PerformanceMode)Mathf.Clamp(
                PlayerPrefs.GetInt(ModeKey), 0, (int)PerformanceMode.Performance);
        Apply(CurrentMode);
    }

    public void SetBatterySaver() { SetMode(PerformanceMode.BatterySaver); }
    public void SetBalanced() { SetMode(PerformanceMode.Balanced); }
    public void SetPerformance() { SetMode(PerformanceMode.Performance); }

    public void SetMode(PerformanceMode mode)
    {
        CurrentMode = mode;
        Apply(mode);
        if (saveModeChanges)
        {
            PlayerPrefs.SetInt(ModeKey, (int)mode);
            PlayerPrefs.Save();
        }
    }

    private static void Apply(PerformanceMode mode)
    {
        QualitySettings.vSyncCount = 0;

        int highestQuality = Mathf.Max(0, QualitySettings.names.Length - 1);
        int qualityLevel = mode == PerformanceMode.BatterySaver
            ? 0
            : mode == PerformanceMode.Balanced
                ? Mathf.Min(1, highestQuality)
                : highestQuality;

        QualitySettings.SetQualityLevel(qualityLevel, true);
        QualitySettings.vSyncCount = 0;

        switch (mode)
        {
            case PerformanceMode.BatterySaver:
                Application.targetFrameRate = 30;
                QualitySettings.shadows = ShadowQuality.Disable;
                QualitySettings.shadowDistance = 0f;
                QualitySettings.pixelLightCount = 1;
                QualitySettings.antiAliasing = 0;
                QualitySettings.lodBias = 0.7f;
                break;

            case PerformanceMode.Balanced:
                Application.targetFrameRate = 30;
                QualitySettings.shadows = ShadowQuality.HardOnly;
                QualitySettings.shadowDistance = 35f;
                QualitySettings.pixelLightCount = 2;
                QualitySettings.antiAliasing = 2;
                QualitySettings.lodBias = 1f;
                break;

            case PerformanceMode.Performance:
                Application.targetFrameRate = 60;
                QualitySettings.shadows = ShadowQuality.All;
                QualitySettings.shadowDistance = 65f;
                QualitySettings.pixelLightCount = 4;
                QualitySettings.antiAliasing = 2;
                QualitySettings.lodBias = 1.5f;
                break;
        }
    }
}