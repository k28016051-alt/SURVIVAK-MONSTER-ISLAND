using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Локальное сохранение построек, прочности, содержимого сундуков и состояния дверей.
/// Каждый сохраняемый prefab должен иметь BuildingSaveIdentity и быть добавлен в реестр.
/// </summary>
[DisallowMultipleComponent]
public class BuildingSaveSystem : MonoBehaviour
{
    [Serializable] public class PrefabEntry { public string prefabKey; public GameObject prefab; }

    [Serializable] private class BuildingRecord
    {
        public string id;
        public string prefabKey;
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 scale;
        public string chestJson;
        public bool doorOpen;
        public bool hasDoor;
        public float structureHealth;
        public bool hasStructureHealth;
        public string cupboardJson;
    }

    [Serializable] private class SaveData { public List<BuildingRecord> buildings = new List<BuildingRecord>(); }

    [Header("Реестр prefab построек/дверей/сундуков")]
    [SerializeField] private PrefabEntry[] prefabs;
    [SerializeField] private bool loadOnStart = true;
    [SerializeField] private bool saveEveryThirtySeconds = true;
    [SerializeField, Min(1)] private int maxSavedObjects = 500;

    private const string SaveKey = "SURVIVAK_BUILDINGS_V1";
    private float timer;

    private void Start()
    {
        if (loadOnStart) LoadBuildings();
    }

    private void Update()
    {
        if (!saveEveryThirtySeconds) return;
        timer += Time.unscaledDeltaTime;
        if (timer >= 30f)
        {
            timer = 0f;
            SaveBuildings();
        }
    }

    public void SaveBuildings()
    {
        SaveData data = new SaveData();
        BuildingSaveIdentity[] identities = FindObjectsByType<BuildingSaveIdentity>(FindObjectsSortMode.None);

        foreach (BuildingSaveIdentity identity in identities)
        {
            if (identity == null || string.IsNullOrWhiteSpace(identity.PrefabKey)) continue;
            identity.EnsureId();

            StorageChest chest = identity.GetComponentInChildren<StorageChest>(true);
            DoorLock door = identity.GetComponentInChildren<DoorLock>(true);
            CombatStructureHealth structureHealth = identity.GetComponentInChildren<CombatStructureHealth>(true);
            TerritoryCupboard cupboard = identity.GetComponentInChildren<TerritoryCupboard>(true);

            data.buildings.Add(new BuildingRecord
            {
                id = identity.PersistentId,
                prefabKey = identity.PrefabKey,
                position = identity.transform.position,
                rotation = identity.transform.rotation,
                scale = identity.transform.localScale,
                chestJson = chest != null ? chest.SaveToJson() : string.Empty,
                hasDoor = door != null,
                doorOpen = door != null && door.IsOpen,
                hasStructureHealth = structureHealth != null,
                structureHealth = structureHealth != null ? structureHealth.CurrentHealth : 0f,
                cupboardJson = cupboard != null ? cupboard.SaveToJson() : string.Empty
            });

            if (data.buildings.Count >= Mathf.Max(1, maxSavedObjects)) break;
        }

        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public void LoadBuildings()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) return;

        SaveData data;
        try
        {
            data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
        }
        catch (Exception e)
        {
            Debug.LogWarning("SURVIVAK: ошибка загрузки построек: " + e.Message);
            return;
        }

        if (data == null || data.buildings == null) return;

        foreach (BuildingRecord record in data.buildings)
        {
            if (record == null || string.IsNullOrWhiteSpace(record.id)) continue;

            BuildingSaveIdentity identity = FindById(record.id);
            if (identity == null)
            {
                GameObject prefab = FindPrefab(record.prefabKey);
                if (prefab == null)
                {
                    Debug.LogWarning("SURVIVAK: не найден prefab постройки: " + record.prefabKey);
                    continue;
                }

                GameObject instance = Instantiate(prefab, record.position, record.rotation);
                identity = instance.GetComponent<BuildingSaveIdentity>();
                if (identity == null) identity = instance.AddComponent<BuildingSaveIdentity>();
                identity.Configure(record.prefabKey, record.id);
            }

            identity.transform.SetPositionAndRotation(record.position, record.rotation);
            identity.transform.localScale = record.scale;

            StorageChest chest = identity.GetComponentInChildren<StorageChest>(true);
            if (chest != null && !string.IsNullOrEmpty(record.chestJson))
                chest.LoadFromJson(record.chestJson);

            DoorLock door = identity.GetComponentInChildren<DoorLock>(true);
            if (door != null && record.hasDoor)
                door.SetOpenForLoad(record.doorOpen);

            CombatStructureHealth structureHealth = identity.GetComponentInChildren<CombatStructureHealth>(true);
            if (structureHealth != null && record.hasStructureHealth)
                structureHealth.SetHealthForLoad(record.structureHealth);

            TerritoryCupboard cupboard = identity.GetComponentInChildren<TerritoryCupboard>(true);
            if (cupboard != null && !string.IsNullOrEmpty(record.cupboardJson))
                cupboard.LoadFromJson(record.cupboardJson);
        }
    }

    private BuildingSaveIdentity FindById(string id)
    {
        BuildingSaveIdentity[] all = FindObjectsByType<BuildingSaveIdentity>(FindObjectsSortMode.None);
        foreach (BuildingSaveIdentity item in all)
            if (item != null && item.PersistentId == id) return item;
        return null;
    }

    private GameObject FindPrefab(string key)
    {
        if (prefabs == null) return null;
        foreach (PrefabEntry entry in prefabs)
            if (entry != null && entry.prefab != null && entry.prefabKey == key)
                return entry.prefab;
        return null;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveBuildings();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) SaveBuildings();
    }

    private void OnApplicationQuit()
    {
        SaveBuildings();
    }
}
