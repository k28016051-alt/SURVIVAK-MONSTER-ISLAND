#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Добавляет базовые материалы и освещение к процедурному тестовому острову.</summary>
public static class IslandPresentationSetup
{
    private const string MaterialFolder = "Assets/Art/Generated";

    [MenuItem("SURVIVAK/Оформить тестовый остров")]
    public static void Apply()
    {
        if (Object.FindFirstObjectByType<Terrain>() == null)
        {
            EditorUtility.DisplayDialog("SURVIVAK", "Сначала создай тестовый остров.", "OK");
            return;
        }

        EnsureFolder("Assets/Art");
        EnsureFolder(MaterialFolder);

        Material ground = GetOrCreate("Island_Ground", new Color(0.24f, 0.34f, 0.19f));
        Material foliage = GetOrCreate("Island_Foliage", new Color(0.12f, 0.29f, 0.15f));
        Material rock = GetOrCreate("Island_Rock", new Color(0.31f, 0.32f, 0.29f));
        Material road = GetOrCreate("Island_Road", new Color(0.30f, 0.25f, 0.17f));
        Material water = GetOrCreate("Island_Water", new Color(0.035f, 0.24f, 0.31f));
        Material wood = GetOrCreate("Island_Wood", new Color(0.29f, 0.17f, 0.09f));
        Material ruins = GetOrCreate("Island_Ruins", new Color(0.43f, 0.42f, 0.35f));

        int changed = 0;
        Renderer[] renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        foreach (Renderer renderer in renderers)
        {
            string objectName = renderer.gameObject.name;
            Material selected = null;

            if (objectName.Contains("Ocean")) selected = water;
            else if (objectName.Contains("Road")) selected = road;
            else if (objectName.Contains("Trunk") || objectName.Contains("Barrel") || objectName.Contains("Crate") || objectName.Contains("Wreck")) selected = wood;
            else if (objectName.Contains("Pine_Crown") || objectName.Contains("Foliage")) selected = foliage;
            else if (objectName.Contains("Rock") || objectName.Contains("Stone") || objectName.Contains("Ore") || objectName.Contains("Coral")) selected = rock;
            else if (objectName.Contains("Ruins") || objectName.Contains("Altar") || objectName.Contains("Cave")) selected = ruins;

            if (selected == null) continue;
            renderer.sharedMaterial = selected;
            changed++;
        }

        Terrain terrain = Object.FindFirstObjectByType<Terrain>();
        if (terrain != null)
        {
            terrain.materialTemplate = ground;
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 6f;
            terrain.basemapDistance = 700f;
        }

        ConfigureLighting();
        SceneView.RepaintAll();
        EditorSceneManagerUtility.MarkActiveSceneDirty();
        Debug.Log($"SURVIVAK: базовое оформление применено. Обработано объектов: {changed}. Это материалы-блок-аут, не финальная графика.");
        if (!Application.isBatchMode)
            EditorUtility.DisplayDialog("SURVIVAK", $"Оформление применено. Объектов с материалами: {changed}. Сохрани сцену (Ctrl+S).", "OK");
    }

    private static void ConfigureLighting()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.40f, 0.55f, 0.68f);
        RenderSettings.ambientEquatorColor = new Color(0.28f, 0.34f, 0.28f);
        RenderSettings.ambientGroundColor = new Color(0.12f, 0.13f, 0.10f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.58f, 0.68f, 0.67f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 90f;
        RenderSettings.fogEndDistance = 260f;

        Light sun = null;
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (Light light in lights)
        {
            if (light.type == LightType.Directional)
            {
                sun = light;
                break;
            }
        }

        if (sun == null)
        {
            GameObject sunObject = new GameObject("SURVIVAK_Sun");
            sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
        }

        sun.name = "SURVIVAK_Sun";
        sun.color = new Color(1f, 0.88f, 0.72f);
        sun.intensity = 1.15f;
        sun.transform.rotation = Quaternion.Euler(42f, -32f, 0f);
        RenderSettings.sun = sun;
    }

    private static Material GetOrCreate(string name, Color color)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        string folder = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }
}

internal static class EditorSceneManagerUtility
{
    public static void MarkActiveSceneDirty()
    {
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }
}
#endif
