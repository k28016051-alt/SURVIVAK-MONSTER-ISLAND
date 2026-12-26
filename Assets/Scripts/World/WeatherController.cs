using UnityEngine;

public class WeatherController : MonoBehaviour
{
    public enum Weather { Clear, Cloudy, Rain, Storm, Fog }
    [SerializeField] private Weather startingWeather = Weather.Clear;
    [SerializeField] private ParticleSystem rain;
    [SerializeField] private ParticleSystem stormRain;
    [SerializeField] private ParticleSystem lightningFlash;
    [SerializeField] private Light sun;
    [SerializeField] private float clearFogDensity = 0.002f;
    [SerializeField] private float fogFogDensity = 0.025f;
    [SerializeField] private Color clearFogColor = new Color(0.65f, 0.75f, 0.85f);
    [SerializeField] private Color stormFogColor = new Color(0.28f, 0.32f, 0.38f);

    public Weather CurrentWeather { get; private set; }

    private void Start() { SetWeather(startingWeather); }

    public void SetClear() { SetWeather(Weather.Clear); }
    public void SetCloudy() { SetWeather(Weather.Cloudy); }
    public void SetRain() { SetWeather(Weather.Rain); }
    public void SetStorm() { SetWeather(Weather.Storm); }
    public void SetFog() { SetWeather(Weather.Fog); }

    public void SetWeather(Weather weather)
    {
        CurrentWeather = weather;
        StopEffect(rain);
        StopEffect(stormRain);
        StopEffect(lightningFlash);

        RenderSettings.fog = weather == Weather.Fog || weather == Weather.Storm;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = weather == Weather.Fog ? fogFogDensity :
            weather == Weather.Storm ? fogFogDensity * 0.65f : clearFogDensity;
        RenderSettings.fogColor = weather == Weather.Storm ? stormFogColor : clearFogColor;

        if (weather == Weather.Rain && rain != null) rain.Play();
        if (weather == Weather.Storm)
        {
            if (stormRain != null) stormRain.Play();
            if (sun != null) sun.intensity *= 0.65f;
        }
    }

    // Назначь этот метод кнопке/событию молнии. Particle System должна иметь короткую вспышку.
    public void PlayLightning()
    {
        if (CurrentWeather == Weather.Storm && lightningFlash != null)
            lightningFlash.Play();
    }

    private static void StopEffect(ParticleSystem effect)
    {
        if (effect != null) effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}