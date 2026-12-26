using System;
using System.Collections.Generic;
using System.IO;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Server-only world persistence for registered building prefabs.
/// Attach to a scene object and fill the prefab registry before running a dedicated server.
/// </summary>
[DisallowMultipleComponent]
public class ServerWorldPersistence : MonoBehaviour
{
    [Serializable] public class PrefabEntry { public string key; public GameObject prefab; }
    [Serializable] private class WorldData { public List<BuildingRecord> buildings = new List<BuildingRecord>(); }
    [Serializable] private class BuildingRecord
    {
        public string id;
        public string prefabKey;
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 scale;
        public string chestJson;
        public string cupboardJson;
        public bool hasDoor;
        public bool doorOpen;
        public bool hasHealth;
        public float health;
    }

    [SerializeField] private PrefabEntry[] buildingPrefabs;
    [SerializeField, Min(10f)] private float saveInterval = 30f;
    [SerializeField, Min(1)] private int maxBuildings = 2000;
    private float timer;
    private bool monthlyWipeChecked;
    private NetworkManager subscribedManager;
    private string SavePath => Path.Combine(Application.persistentDataPath, "survivak_world_server.json");
    private string WipeStatePath => Path.Combine(Application.persistentDataPath, "survivak_monthly_wipe.json");
    private string ProfileDirectory => Path.Combine(Application.persistentDataPath, "survivak_profiles");

    private void OnEnable()
    {
        subscribedManager = NetworkManager.Singleton;
        if (subscribedManager != null) subscribedManager.OnServerStarted += HandleServerStarted;
    }

    private void Start()
    {
        if (IsServer()) { EnsureMonthlyWipe(); LoadWorld(); }
    }

    private void OnDisable()
    {
        if (subscribedManager != null) subscribedManager.OnServerStarted -= HandleServerStarted;
        if (IsServer()) SaveWorld();
    }

    private void HandleServerStarted() { EnsureMonthlyWipe(); LoadWorld(); }

    private void Update()
    {
        if (!IsServer()) return;
        timer += Time.unscaledDeltaTime;
        if (timer >= saveInterval) { timer = 0f; SaveWorld(); }
    }

    /// <summary>
    /// Performs one server-side wipe when the UTC calendar month changes.
    /// The first launch only creates the marker and deliberately preserves existing data.
    /// Account records are stored by Auth API elsewhere and are never touched here.
    /// </summary>
    private void EnsureMonthlyWipe()
    {
        if (!IsServer() || monthlyWipeChecked) return;
        monthlyWipeChecked = true;
        string currentMonth = DateTime.UtcNow.ToString("yyyy-MM");
        try
        {
            if (!File.Exists(WipeStatePath))
            {
                WriteWipeState(currentMonth);
                Debug.Log("SURVIVAK: monthly wipe schedule initialized for UTC " + currentMonth + "; existing data preserved.");
                return;
            }

            string previousMonth = File.ReadAllText(WipeStatePath).Trim();
            if (!System.Text.RegularExpressions.Regex.IsMatch(previousMonth, @"^\d{4}-\d{2}$"))
            {
                Debug.LogError("SURVIVAK: monthly wipe state is invalid. Data was preserved; check " + WipeStatePath);
                return;
            }

            if (string.Equals(previousMonth, currentMonth, StringComparison.Ordinal)) return;

            if (File.Exists(SavePath)) File.Delete(SavePath);
            if (Directory.Exists(ProfileDirectory)) Directory.Delete(ProfileDirectory, true);
            WriteWipeState(currentMonth);
            Debug.LogWarning("SURVIVAK: monthly UTC wipe completed (" + previousMonth + " -> " + currentMonth + "). World and character profiles were reset; account records were preserved.");
        }
        catch (Exception e)
        {
            Debug.LogError("SURVIVAK: monthly wipe failed; check server storage permissions. " + e.Message);
        }
    }

    private void WriteWipeState(string month)
    {
        string directory = Path.GetDirectoryName(WipeStatePath);
        if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
        string tempPath = WipeStatePath + ".tmp";
        File.WriteAllText(tempPath, month);
        if (File.Exists(WipeStatePath)) File.Delete(WipeStatePath);
        File.Move(tempPath, WipeStatePath);
    }

    public void SaveWorld()
    {
        if (!IsServer()) return;
        WorldData data = new WorldData();
        BuildingSaveIdentity[] all = FindObjectsByType<BuildingSaveIdentity>(FindObjectsSortMode.None);
        foreach (BuildingSaveIdentity identity in all)
        {
            if (identity == null || string.IsNullOrWhiteSpace(identity.PrefabKey)) continue;
            identity.EnsureId();
            StorageChest chest = identity.GetComponentInChildren<StorageChest>(true);
            TerritoryCupboard cupboard = identity.GetComponentInChildren<TerritoryCupboard>(true);
            DoorLock door = identity.GetComponentInChildren<DoorLock>(true);
            CombatStructureHealth structure = identity.GetComponentInChildren<CombatStructureHealth>(true);
            data.buildings.Add(new BuildingRecord {
                id = identity.PersistentId, prefabKey = identity.PrefabKey,
                position = identity.transform.position, rotation = identity.transform.rotation,
                scale = identity.transform.localScale,
                chestJson = chest != null ? chest.SaveToJson() : "",
                cupboardJson = cupboard != null ? cupboard.SaveToJson() : "",
                hasDoor = door != null, doorOpen = door != null && door.IsOpen,
                hasHealth = structure != null, health = structure != null ? structure.CurrentHealth : 0f
            });
            if (data.buildings.Count >= maxBuildings) break;
        }

        try
        {
            string directory = Path.GetDirectoryName(SavePath);
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
            string tempPath = SavePath + ".tmp";
            File.WriteAllText(tempPath, JsonUtility.ToJson(data));
            if (File.Exists(SavePath)) File.Delete(SavePath);
            File.Move(tempPath, SavePath);
        }
        catch (Exception e) { Debug.LogError("SURVIVAK server save failed: " + e.Message); }
    }

    public void LoadWorld()
    {
        if (!IsServer() || !File.Exists(SavePath)) return;
        WorldData data;
        try { data = JsonUtility.FromJson<WorldData>(File.ReadAllText(SavePath)); }
        catch (Exception e) { Debug.LogError("SURVIVAK server load failed: " + e.Message); return; }
        if (data == null || data.buildings == null) return;

        foreach (BuildingRecord record in data.buildings)
        {
            if (record == null || string.IsNullOrWhiteSpace(record.id)) continue;
            BuildingSaveIdentity identity = FindIdentity(record.id);
            if (identity == null)
            {
                GameObject prefab = FindPrefab(record.prefabKey);
                if (prefab == null) { Debug.LogWarning("SURVIVAK: server prefab not registered: " + record.prefabKey); continue; }
                GameObject instance = Instantiate(prefab, record.position, record.rotation);
                identity = instance.GetComponent<BuildingSaveIdentity>();
                if (identity == null) identity = instance.AddComponent<BuildingSaveIdentity>();
                identity.Configure(record.prefabKey, record.id);
            }

            identity.transform.SetPositionAndRotation(record.position, record.rotation);
            identity.transform.localScale = record.scale;
            StorageChest chest = identity.GetComponentInChildren<StorageChest>(true);
            if (chest != null && !string.IsNullOrEmpty(record.chestJson)) chest.LoadFromJson(record.chestJson);
            TerritoryCupboard cupboard = identity.GetComponentInChildren<TerritoryCupboard>(true);
            if (cupboard != null && !string.IsNullOrEmpty(record.cupboardJson)) cupboard.LoadFromJson(record.cupboardJson);
            DoorLock door = identity.GetComponentInChildren<DoorLock>(true);
            if (door != null && record.hasDoor) door.SetOpenForLoad(record.doorOpen);
            CombatStructureHealth structure = identity.GetComponentInChildren<CombatStructureHealth>(true);
            if (structure != null && record.hasHealth) structure.SetHealthForLoad(record.health);
            NetworkObject networkObject = identity.GetComponent<NetworkObject>();
            if (networkObject != null && !networkObject.IsSpawned) networkObject.Spawn(true);
        }
    }

    private BuildingSaveIdentity FindIdentity(string id)
    {
        foreach (BuildingSaveIdentity item in FindObjectsByType<BuildingSaveIdentity>(FindObjectsSortMode.None))
            if (item != null && item.PersistentId == id) return item;
        return null;
    }

    private GameObject FindPrefab(string key)
    {
        if (buildingPrefabs == null) return null;
        foreach (PrefabEntry entry in buildingPrefabs)
            if (entry != null && entry.prefab != null && entry.key == key) return entry.prefab;
        return null;
    }

    private bool IsServer()
    {
        NetworkManager manager = NetworkManager.Singleton;
        return manager != null && manager.IsServer;
    }

    private void OnApplicationPause(bool paused) { if (paused) SaveWorld(); }
    private void OnApplicationQuit() { SaveWorld(); }
}
