using UnityEngine;
public class MobileGraphicsSettings : MonoBehaviour
{
    public enum Preset { BatterySaver, Balanced, High }
    [SerializeField] private Preset startupPreset=Preset.Balanced;
    [SerializeField] private bool applyOnStart=true;
    private const string SaveKey="SURVIVAK_GRAPHICS_PRESET";
    private void Start()
    {
        if(!applyOnStart) return;
        int saved=PlayerPrefs.GetInt(SaveKey,(int)startupPreset);
        ApplyPreset((Preset)Mathf.Clamp(saved,0,2));
    }
    public void SetBatterySaver() { ApplyAndSave(Preset.BatterySaver); }
    public void SetBalanced() { ApplyAndSave(Preset.Balanced); }
    public void SetHigh() { ApplyAndSave(Preset.High); }
    public void ApplyAndSave(Preset p) { ApplyPreset(p); PlayerPrefs.SetInt(SaveKey,(int)p); PlayerPrefs.Save(); }
    public void ApplyPreset(Preset p)
    {
        QualitySettings.vSyncCount=0;
        switch(p)
        {
            case Preset.BatterySaver:
                Application.targetFrameRate=30; QualitySettings.shadows=ShadowQuality.Disable;
                QualitySettings.antiAliasing=0; QualitySettings.shadowDistance=15f; QualitySettings.lodBias=0.7f; break;
            case Preset.Balanced:
                Application.targetFrameRate=45; QualitySettings.shadows=ShadowQuality.HardOnly;
                QualitySettings.antiAliasing=2; QualitySettings.shadowDistance=35f; QualitySettings.lodBias=1f; break;
            case Preset.High:
                Application.targetFrameRate=60; QualitySettings.shadows=ShadowQuality.All;
                QualitySettings.antiAliasing=4; QualitySettings.shadowDistance=60f; QualitySettings.lodBias=1.5f; break;
        }
    }
}