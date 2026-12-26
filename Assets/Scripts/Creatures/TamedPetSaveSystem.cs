using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Локальное сохранение приручённых существ. Для каждого вида нужен prefab с PetSaveIdentity
/// и уникальным prefabKey, зарегистрированный в Inspector.
/// </summary>
[DisallowMultipleComponent]
public class TamedPetSaveSystem : MonoBehaviour
{
    [Serializable]
    public class PrefabEntry
    {
        public string prefabKey;
        public GameObject prefab;
    }

    [Serializable]
    private class PetRecord
    {
        public string persistentId;
        public string prefabKey;
        public string petName;
        public Vector3 position;
        public Quaternion rotation;
        public int command;
        public string geneticsJson;
        public string progressionJson;
        public string equipmentJson;
        public string breedingJson;
    }

    [Serializable]
    private class PetSaveData
    {
        public List<PetRecord> pets = new List<PetRecord>();
    }

    [Header("Реестр префабов питомцев")]
    [SerializeField] private PrefabEntry[] prefabs;
    [SerializeField] private Transform player;
    [SerializeField, Min(1)] private int maxSavedPets = 50;
    [SerializeField] private bool loadOnStart = true;
    [SerializeField] private bool saveEveryThirtySeconds = true;

    private const string SaveKey = "SURVIVAK_TAMED_PETS_V2";
    private float saveTimer;

    private void Awake()
    {
        if (player == null) player = transform;
    }

    private void Start()
    {
        if (loadOnStart) LoadPets();
    }

    private void Update()
    {
        if (!saveEveryThirtySeconds) return;
        saveTimer += Time.unscaledDeltaTime;
        if (saveTimer >= 30f)
        {
            saveTimer = 0f;
            SavePets();
        }
    }

    public void SavePets()
    {
        PetSaveData data = new PetSaveData();
        HashSet<string> savedIds = new HashSet<string>();
        PetSaveIdentity[] identities = FindObjectsByType<PetSaveIdentity>(FindObjectsSortMode.None);

        foreach (PetSaveIdentity identity in identities)
        {
            if (identity == null || !identity.IsTamed || identity.Owner != player ||
                string.IsNullOrWhiteSpace(identity.PrefabKey)) continue;

            identity.EnsureId();
            if (!savedIds.Add(identity.PersistentId)) continue;

            CreatureGenetics genetics = identity.GetComponent<CreatureGenetics>();
            PetProgression progression = identity.GetComponent<PetProgression>();
            DinosaurEquipment equipment = identity.GetComponent<DinosaurEquipment>();
            DinosaurBreeding breeding = identity.GetComponent<DinosaurBreeding>();

            data.pets.Add(new PetRecord
            {
                persistentId = identity.PersistentId,
                prefabKey = identity.PrefabKey,
                petName = identity.ReadPetName(),
                position = identity.transform.position,
                rotation = identity.transform.rotation,
                command = identity.ReadCommand(),
                geneticsJson = genetics != null ? genetics.SaveToJson() : string.Empty,
                progressionJson = progression != null ? progression.SaveToJson() : string.Empty,
                equipmentJson = equipment != null ? equipment.SaveToJson() : string.Empty,
                breedingJson = breeding != null ? breeding.SaveToJson() : string.Empty
            });

            if (data.pets.Count >= Mathf.Max(1, maxSavedPets)) break;
        }

        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public void LoadPets()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) return;

        PetSaveData data;
        try
        {
            data = JsonUtility.FromJson<PetSaveData>(PlayerPrefs.GetString(SaveKey));
        }
        catch (Exception exception)
        {
            Debug.LogWarning("SURVIVAK: ошибка чтения питомцев: " + exception.Message);
            return;
        }

        if (data == null || data.pets == null) return;

        foreach (PetRecord record in data.pets)
        {
            if (record == null || string.IsNullOrWhiteSpace(record.prefabKey)) continue;

            string persistentId = string.IsNullOrWhiteSpace(record.persistentId)
                ? Guid.NewGuid().ToString("N")
                : record.persistentId;

            PetSaveIdentity identity = FindById(persistentId);
            if (identity == null)
            {
                GameObject prefab = FindPrefab(record.prefabKey);
                if (prefab == null)
                {
                    Debug.LogWarning("SURVIVAK: не найден prefab питомца с ключом: " + record.prefabKey);
                    continue;
                }

                GameObject instance = Instantiate(prefab, record.position, record.rotation);
                identity = instance.GetComponent<PetSaveIdentity>();
                if (identity == null)
                {
                    Debug.LogWarning("SURVIVAK: на prefab " + record.prefabKey + " нет PetSaveIdentity.");
                    Destroy(instance);
                    continue;
                }
            }

            identity.Configure(record.prefabKey, persistentId);
            identity.transform.SetPositionAndRotation(record.position, record.rotation);

            // Сначала восстанавливаем приручение и владельца, затем команду.
            if (!identity.IsTamed) identity.RestoreTamedState();
            identity.BindOwner(player);

            CreatureGenetics genetics = identity.GetComponent<CreatureGenetics>();
            if (genetics != null && !string.IsNullOrEmpty(record.geneticsJson))
                genetics.LoadFromJson(record.geneticsJson);

            PetProgression progression = identity.GetComponent<PetProgression>();
            if (progression != null && !string.IsNullOrEmpty(record.progressionJson))
                progression.LoadFromJson(record.progressionJson);

            DinosaurEquipment equipment = identity.GetComponent<DinosaurEquipment>();
            if (equipment != null && !string.IsNullOrEmpty(record.equipmentJson))
                equipment.LoadFromJson(record.equipmentJson);

            DinosaurBreeding breeding = identity.GetComponent<DinosaurBreeding>();
            if (breeding != null && !string.IsNullOrEmpty(record.breedingJson))
                breeding.LoadFromJson(record.breedingJson);

            identity.RestorePetName(record.petName);
            identity.RestoreCommand(record.command);
        }
    }

    private PetSaveIdentity FindById(string id)
    {
        PetSaveIdentity[] identities = FindObjectsByType<PetSaveIdentity>(FindObjectsSortMode.None);
        foreach (PetSaveIdentity identity in identities)
            if (identity != null && identity.PersistentId == id) return identity;
        return null;
    }

    private GameObject FindPrefab(string key)
    {
        if (prefabs == null || string.IsNullOrWhiteSpace(key)) return null;
        foreach (PrefabEntry entry in prefabs)
            if (entry != null && entry.prefab != null && entry.prefabKey == key)
                return entry.prefab;
        return null;
    }

    private void OnApplicationPause(bool paused) { if (paused) SavePets(); }
    private void OnApplicationFocus(bool focused) { if (!focused) SavePets(); }
    private void OnApplicationQuit() { SavePets(); }
}
