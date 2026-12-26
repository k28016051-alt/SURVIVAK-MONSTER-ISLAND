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

    private const string SaveKey = "SURVIVAK_TAMED_PETS_V1";
    private float saveTimer;
    private readonly List<GameObject> restoredPets = new List<GameObject>();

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
        PetSaveIdentity[] identities = FindObjectsByType<PetSaveIdentity>(FindObjectsSortMode.None);

        foreach (PetSaveIdentity identity in identities)
        {
            if (identity == null || !identity.IsTamed || identity.Owner != player ||
                string.IsNullOrWhiteSpace(identity.PrefabKey)) continue;

            data.pets.Add(new PetRecord
            {
                prefabKey = identity.PrefabKey,
                petName = identity.ReadPetName(),
                position = identity.transform.position,
                rotation = identity.transform.rotation,
                command = identity.ReadCommand(),
                geneticsJson = identity.GetComponent<CreatureGenetics>() != null ? identity.GetComponent<CreatureGenetics>().SaveToJson() : string.Empty,
                progressionJson = identity.GetComponent<PetProgression>() != null ? identity.GetComponent<PetProgression>().SaveToJson() : string.Empty,
                equipmentJson = identity.GetComponent<DinosaurEquipment>() != null ? identity.GetComponent<DinosaurEquipment>().SaveToJson() : string.Empty,
                breedingJson = identity.GetComponent<DinosaurBreeding>() != null ? identity.GetComponent<DinosaurBreeding>().SaveToJson() : string.Empty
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

        foreach (GameObject oldPet in restoredPets)
            if (oldPet != null) Destroy(oldPet);
        restoredPets.Clear();

        foreach (PetRecord record in data.pets)
        {
            if (record == null) continue;
            GameObject prefab = FindPrefab(record.prefabKey);
            if (prefab == null)
            {
                Debug.LogWarning("SURVIVAK: не найден prefab питомца с ключом: " + record.prefabKey);
                continue;
            }

            GameObject instance = Instantiate(prefab, record.position, record.rotation);
            PetSaveIdentity identity = instance.GetComponent<PetSaveIdentity>();
            if (identity == null)
            {
                Debug.LogWarning("SURVIVAK: на prefab " + record.prefabKey + " нет PetSaveIdentity.");
                Destroy(instance);
                continue;
            }

            identity.Configure(record.prefabKey);
            restoredPets.Add(instance);

            // Компоненты приручения должны получить владельца до восстановления команды.
            if (!identity.IsTamed)
            {
                DinosaurTaming land = instance.GetComponent<DinosaurTaming>();
                if (land != null) land.SetTamedForLoad();

                UnderwaterCreatureTaming water = instance.GetComponent<UnderwaterCreatureTaming>();
                if (water != null) water.SetTamedForLoad();

                PetCompanionController companion = instance.GetComponent<PetCompanionController>();
                if (companion != null) companion.SetTamed(true);
            }

            CreatureGenetics genetics = instance.GetComponent<CreatureGenetics>();
            if (genetics != null) genetics.LoadFromJson(record.geneticsJson);
            PetProgression progression = instance.GetComponent<PetProgression>();
            if (progression != null) progression.LoadFromJson(record.progressionJson);
            DinosaurEquipment equipment = instance.GetComponent<DinosaurEquipment>();
            if (equipment != null) equipment.LoadFromJson(record.equipmentJson);
            DinosaurBreeding breeding = instance.GetComponent<DinosaurBreeding>();
            if (breeding != null) breeding.LoadFromJson(record.breedingJson);

            identity.BindOwner(player);
            identity.RestorePetName(record.petName);
            identity.RestoreCommand(record.command);
        }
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
