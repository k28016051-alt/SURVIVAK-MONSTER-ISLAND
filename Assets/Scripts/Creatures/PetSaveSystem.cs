using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Локальное сохранение прирученных питомцев; prefab для восстановления должны быть в Resources.</summary>
public class PetSaveSystem : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField, Min(5f)] private float saveInterval = 30f;
    [SerializeField] private bool saveOnPause = true;
    private const string SaveKey = "SURVIVAK_TAMED_PETS_V1";
    private float timer;
    [Serializable] private class SaveData { public List<PetData> pets = new List<PetData>(); }
    [Serializable] private class PetData
    {
        public string id, prefabKey, petName, progressionJson;
        public int command;
        public Vector3 position;
        public Quaternion rotation;
    }
    private void Awake()
    {
        if (player == null)
        {
            Health health = FindObjectOfType<Health>();
            if (health != null) player = health.transform;
        }
    }
    private void Start() { Load(); }
    private void Update()
    {
        timer += Time.unscaledDeltaTime;
        if (timer >= Mathf.Max(5f, saveInterval)) { timer = 0f; Save(); }
    }
    public void Save()
    {
        SaveData data = new SaveData();
        foreach (PetSaveIdentity identity in FindObjectsOfType<PetSaveIdentity>())
        {
            if (identity == null || !identity.IsTamed) continue;
            identity.EnsureId();
            if (identity.Owner == null && player != null) identity.BindOwner(player);
            PetProgression progression = identity.GetComponent<PetProgression>();
            data.pets.Add(new PetData {
                id = identity.PersistentId, prefabKey = identity.PrefabKey,
                petName = identity.ReadPetName(), command = identity.ReadCommand(),
                position = identity.transform.position, rotation = identity.transform.rotation,
                progressionJson = progression != null ? progression.SaveToJson() : string.Empty
            });
        }
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }
    public void Load()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) return;
        SaveData data;
        try { data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey)); }
        catch (Exception e) { Debug.LogWarning("SURVIVAK: ошибка загрузки питомцев: " + e.Message); return; }
        if (data == null || data.pets == null) return;
        foreach (PetData saved in data.pets)
        {
            if (saved == null || string.IsNullOrWhiteSpace(saved.id)) continue;
            PetSaveIdentity identity = FindById(saved.id);
            if (identity == null)
            {
                GameObject prefab = FindResourcePrefab(saved.prefabKey);
                if (prefab == null)
                {
                    Debug.LogWarning("SURVIVAK: prefab питомца не найден в Resources: " + saved.prefabKey);
                    continue;
                }
                GameObject instance = Instantiate(prefab, saved.position, saved.rotation);
                identity = instance.GetComponent<PetSaveIdentity>();
                if (identity == null) identity = instance.AddComponent<PetSaveIdentity>();
            }
            identity.Configure(saved.prefabKey, saved.id);
            identity.transform.SetPositionAndRotation(saved.position, saved.rotation);
            identity.RestoreTamedState();
            identity.RestorePetName(saved.petName);
            if (player != null) identity.BindOwner(player);
            identity.RestoreCommand(saved.command);
            PetProgression progression = identity.GetComponent<PetProgression>();
            if (progression != null && !string.IsNullOrEmpty(saved.progressionJson))
                progression.LoadFromJson(saved.progressionJson);
        }
    }
    private PetSaveIdentity FindById(string id)
    {
        foreach (PetSaveIdentity identity in FindObjectsOfType<PetSaveIdentity>())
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