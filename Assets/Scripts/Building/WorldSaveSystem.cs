using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Локальное сохранение построек, содержимого сундуков и состояния дверей.</summary>
public class WorldSaveSystem : MonoBehaviour
{
    [SerializeField, Min(5f)] private float saveInterval = 30f;
    [SerializeField] private bool saveOnPause = true;
    private const string SaveKey = "SURVIVAK_WORLD_BUILDINGS_V1";
    private float timer;
    [Serializable] private class WorldData { public List<BuildingData> buildings = new List<BuildingData>(); }
    [Serializable] private class BuildingData
    {
        public string id, prefabKey, chestJson;
        public Vector3 position, scale;
        public Quaternion rotation;
        public bool hasDoor, doorOpen;
    }
    private void Start() { Load(); }

    private void Update()
    {
        timer += Time.unscaledDeltaTime;
        if (timer >= Mathf.Max(5f, saveInterval)) { timer = 0f; Save(); }
    }
    public void Save()
    {
        WorldData data = new WorldData();
        foreach (BuildableStructure structure in FindObjectsOfType<BuildableStructure>())
        {
            if (structure == null) continue;
            BuildingSaveIdentity identity = structure.GetComponent<BuildingSaveIdentity>();
            if (identity == null) continue;
            identity.EnsureId();
            StorageChest chest = structure.GetComponentInChildren<StorageChest>();
            DoorLock door = structure.GetComponentInChildren<DoorLock>();
            data.buildings.Add(new BuildingData {
                id = identity.PersistentId, prefabKey = identity.PrefabKey,
                position = structure.transform.position, rotation = structure.transform.rotation,
                scale = structure.transform.localScale,
                chestJson = chest != null ? chest.SaveToJson() : string.Empty,
                hasDoor = door != null, doorOpen = door != null && door.IsOpen
            });
        }
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }
    public void Load()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) return;
        WorldData data;
        try { data = JsonUtility.FromJson<WorldData>(PlayerPrefs.GetString(SaveKey)); }
        catch (Exception e) { Debug.LogWarning("SURVIVAK: ошибка загрузки построек: " + e.Message); return; }
        if (data == null || data.buildings == null) return;
        foreach (BuildingData saved in data.buildings)
        {
            if (saved == null || string.IsNullOrWhiteSpace(saved.id)) continue;
            BuildingSaveIdentity identity = FindById(saved.id);
            if (identity == null)
            {
                GameObject prefab = FindResourcePrefab(saved.prefabKey);
                if (prefab == null)
                {
                    Debug.LogWarning("SURVIVAK: prefab постройки не найден в Resources: " + saved.prefabKey);
                    continue;
                }
                GameObject instance = Instantiate(prefab, saved.position, saved.rotation);
                if (instance.GetComponent<BuildableStructure>() == null) instance.AddComponent<BuildableStructure>();
                identity = instance.GetComponent<BuildingSaveIdentity>();
                if (identity == null) identity = instance.AddComponent<BuildingSaveIdentity>();
            }
            identity.Configure(saved.prefabKey, saved.id);
            identity.transform.SetPositionAndRotation(saved.position, saved.rotation);
            identity.transform.localScale = saved.scale;
            StorageChest chest = identity.GetComponentInChildren<StorageChest>();
            if (chest != null && !string.IsNullOrEmpty(saved.chestJson)) chest.LoadFromJson(saved.chestJson);
            DoorLock door = identity.GetComponentInChildren<DoorLock>();
            if (door != null && saved.hasDoor) door.SetOpenForLoad(saved.doorOpen);
        }
    }
    private BuildingSaveIdentity FindById(string id)
    {
        foreach (BuildingSaveIdentity identity in FindObjectsOfType<BuildingSaveIdentity>())
            if (identity != null && identity.PersistentId == id) return identity;
        return null;
    }
    private GameObject FindResourcePrefab(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        foreach (GameObject prefab in Resources.LoadAll<GameObject>(string.Empty))
            if (prefab != null && prefab.name == key) return prefab;
        return null;
    }
    private void OnApplicationPause(bool paused) { if (saveOnPause && paused) Save(); }
    private void OnApplicationQuit() { Save(); }
}