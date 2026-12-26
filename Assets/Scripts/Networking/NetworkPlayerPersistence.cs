using System;
using System.IO;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>Server-side persistent player profile. Client supplies a stable local GUID; account authentication is still required for production.</summary>
[RequireComponent(typeof(NetworkObject))]
public class NetworkPlayerPersistence : NetworkBehaviour
{
    [Serializable]
    private class PlayerProfile
    {
        public string itemInventoryJson;
        public int wood, stone, fiber, metal, highQualityMetal, scrap;
        public float health, hunger, thirst;
        public bool hasPosition;
        public Vector3 position;
        public Quaternion rotation;
        public bool hasRespawnPoint;
        public Vector3 respawnPosition;
        public Quaternion respawnRotation;
    }

    [SerializeField] private InventoryItemData[] itemCatalog;
    [SerializeField, Min(5f)] private float saveInterval = 30f;
    private readonly NetworkVariable<FixedString64Bytes> profileId = new NetworkVariable<FixedString64Bytes>(
        default, NetworkVariableReadPermission.Server, NetworkVariableWritePermission.Server);
    private float saveTimer;
    private bool profileLoaded;
    private string ProfileDirectory => Path.Combine(Application.persistentDataPath, "survivak_profiles");

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            string id = PlayerPrefs.GetString("SURVIVAK_SERVER_PROFILE_ID", "");
            if (!Guid.TryParseExact(id, "N", out _))
            {
                id = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString("SURVIVAK_SERVER_PROFILE_ID", id);
                PlayerPrefs.Save();
            }
            ClaimProfileServerRpc(id);
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer && profileLoaded) SaveProfile();
    }

    private void Update()
    {
        if (!IsServer || !IsSpawned || !profileLoaded) return;
        saveTimer += Time.unscaledDeltaTime;
        if (saveTimer >= Mathf.Max(5f, saveInterval))
        {
            saveTimer = 0f;
            SaveProfile();
        }
    }

    [ServerRpc]
    private void ClaimProfileServerRpc(string requestedId)
    {
        PvPNetworkSession session = FindFirstObjectByType<PvPNetworkSession>();
        string accountId = session != null ? session.GetAccountId(OwnerClientId) : string.Empty;
        string normalized;
        if (!string.IsNullOrWhiteSpace(accountId)) normalized = accountId;
        else
        {
            if (session != null && session.RequiresAccountToken) return;
            if (!Guid.TryParseExact(requestedId, "N", out Guid parsed)) return;
            normalized = parsed.ToString("N");
        }
        foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
        {
            if (client.PlayerObject == null || client.PlayerObject == NetworkObject) continue;
            NetworkPlayerPersistence other = client.PlayerObject.GetComponent<NetworkPlayerPersistence>();
            if (other != null && other.profileId.Value.ToString() == normalized) return;
        }
        profileId.Value = new FixedString64Bytes(normalized);
        PvPPlayerIdentity identity = GetComponent<PvPPlayerIdentity>();
        if (identity != null) identity.Configure(normalized, identity.DisplayName, identity.FactionId);
        LoadProfile();
        profileLoaded = true;
    }

    private string GetProfilePath()
    {
        string id = profileId.Value.ToString();
        if (string.IsNullOrWhiteSpace(id) || id.Length > 64 || id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
        return Path.Combine(ProfileDirectory, id + ".json");
    }

    private void LoadProfile()
    {
        string path = GetProfilePath();
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
        try
        {
            PlayerProfile data = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(path));
            if (data == null) return;
            ItemInventory itemInventory = GetComponent<ItemInventory>();
            if (itemInventory != null && !string.IsNullOrEmpty(data.itemInventoryJson))
            {
                if (itemCatalog == null || itemCatalog.Length == 0)
                    itemCatalog = Resources.LoadAll<InventoryItemData>(string.Empty);
                itemInventory.LoadFromJson(data.itemInventoryJson, itemCatalog);
            }
            Inventory resources = GetComponent<Inventory>();
            if (resources != null)
                resources.SetResourcesFromNetwork(data.wood, data.stone, data.fiber, data.metal, data.highQualityMetal, data.scrap);
            SurvivalNeeds needs = GetComponent<SurvivalNeeds>();
            if (needs != null) needs.SetNeeds(data.hunger, data.thirst);
            global::Health health = GetComponent<global::Health>();
            if (health != null) health.SetHealthForLoad(data.health);
            if (data.hasPosition)
            {
                CharacterController controller = GetComponent<CharacterController>();
                if (controller != null) controller.enabled = false;
                transform.SetPositionAndRotation(data.position, data.rotation);
                if (controller != null) controller.enabled = true;
            }
            if (health != null && data.hasRespawnPoint)
            {
                health.SetRespawnPoint(data.respawnPosition, data.respawnRotation);
                if (data.health <= 0f)
                {
                    CharacterController respawnController = GetComponent<CharacterController>();
                    if (respawnController != null) respawnController.enabled = false;
                    transform.SetPositionAndRotation(data.respawnPosition, data.respawnRotation);
                    if (respawnController != null) respawnController.enabled = true;
                    health.SetHealthForLoad(health.MaxHealth);
                }
            }
            else if (health != null && data.health <= 0f) health.SetHealthForLoad(health.MaxHealth);
        }
        catch (Exception e) { Debug.LogError("SURVIVAK: server player profile load failed: " + e.Message); }
    }

    public void SaveProfile()
    {
        if (!IsServer || !profileLoaded) return;
        string path = GetProfilePath();
        if (string.IsNullOrEmpty(path)) return;
        ItemInventory itemInventory = GetComponent<ItemInventory>();
        Inventory resources = GetComponent<Inventory>();
        SurvivalNeeds needs = GetComponent<SurvivalNeeds>();
        global::Health health = GetComponent<global::Health>();
        bool alive = health == null || !health.IsDead;
        PlayerProfile data = new PlayerProfile
        {
            itemInventoryJson = itemInventory != null ? itemInventory.SaveToJson() : "",
            wood = resources != null ? resources.Wood : 0,
            stone = resources != null ? resources.Stone : 0,
            fiber = resources != null ? resources.Fiber : 0,
            metal = resources != null ? resources.Metal : 0,
            highQualityMetal = resources != null ? resources.HighQualityMetal : 0,
            scrap = resources != null ? resources.Scrap : 0,
            health = health != null ? health.CurrentHealth : 100f,
            hunger = needs != null ? needs.Hunger : 100f,
            thirst = needs != null ? needs.Thirst : 100f,
            hasPosition = alive,
            position = transform.position,
            rotation = transform.rotation
        };
        if (health != null && health.HasCustomRespawnPoint)
        {
            data.hasRespawnPoint = true;
            data.respawnPosition = health.RespawnPosition;
            data.respawnRotation = health.RespawnRotation;
        }
        try
        {
            if (!Directory.Exists(ProfileDirectory)) Directory.CreateDirectory(ProfileDirectory);
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data));
            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);
        }
        catch (Exception e) { Debug.LogError("SURVIVAK: server player profile save failed: " + e.Message); }
    }
}
