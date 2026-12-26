using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

/// <summary>
/// Шкаф территории: хранит ресурсы на содержание базы и запрещает чужое строительство в радиусе.
/// ownerId задаётся идентификатором игрока; друзья добавляются в authorizedPlayerIds.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
public class TerritoryCupboard : NetworkBehaviour
{
    [Header("Владелец и территория")]
    [SerializeField] private string ownerId = "local_player";
    [SerializeField, Min(5f)] private float protectionRadius = 30f;
    [SerializeField] private List<string> authorizedPlayerIds = new List<string>();

    [Header("Ресурсы на содержание")]
    [SerializeField] private int storedWood;
    [SerializeField] private int storedStone;
    [SerializeField] private int storedMetal;
    [SerializeField, Min(60f)] private float upkeepIntervalSeconds = 3600f;
    [SerializeField, Min(0)] private int woodPerCycle = 100;
    [SerializeField, Min(0)] private int stonePerCycle = 50;
    [SerializeField, Min(0)] private int metalPerCycle = 10;
    [SerializeField, Min(0f)] private float decayDamagePerCycle = 100f;

    [Header("Окно рейдов (UTC)")]
    [SerializeField] private bool raidProtectionEnabled = true;
    [SerializeField, Range(0, 23)] private int raidStartUtcHour = 5;
    [SerializeField, Range(1, 24)] private int raidDurationHours = 15;

    private float upkeepTimer;
    private bool upkeepActive = true;
    private long lastClockUtcTicks;
    private const int MaxOfflineUpkeepCycles = 168;
    private readonly NetworkVariable<int> netWood = new NetworkVariable<int>(0);
    private readonly NetworkVariable<int> netStone = new NetworkVariable<int>(0);
    private readonly NetworkVariable<int> netMetal = new NetworkVariable<int>(0);
    private readonly NetworkVariable<bool> netUpkeepActive = new NetworkVariable<bool>(true);

    public override void OnNetworkSpawn()
    {
        netWood.OnValueChanged += OnNetworkStateChanged;
        netStone.OnValueChanged += OnNetworkStateChanged;
        netMetal.OnValueChanged += OnNetworkStateChanged;
        netUpkeepActive.OnValueChanged += OnNetworkUpkeepChanged;
        if (IsServer) PublishNetworkState(); else ApplyNetworkState();
    }

    public override void OnNetworkDespawn()
    {
        netWood.OnValueChanged -= OnNetworkStateChanged;
        netStone.OnValueChanged -= OnNetworkStateChanged;
        netMetal.OnValueChanged -= OnNetworkStateChanged;
        netUpkeepActive.OnValueChanged -= OnNetworkUpkeepChanged;
    }

    private void OnNetworkStateChanged(int previous, int current) { if (!IsServer) ApplyNetworkState(); }
    private void OnNetworkUpkeepChanged(bool previous, bool current) { if (!IsServer) upkeepActive = current; }
    private void ApplyNetworkState()
    {
        storedWood = netWood.Value; storedStone = netStone.Value; storedMetal = netMetal.Value;
        upkeepActive = netUpkeepActive.Value;
    }
    private void PublishNetworkState()
    {
        if (!IsServer || !IsSpawned) return;
        netWood.Value = storedWood; netStone.Value = storedStone; netMetal.Value = storedMetal;
        netUpkeepActive.Value = upkeepActive;
    }

    public string OwnerId => ownerId;
    public float ProtectionRadius => protectionRadius;
    public int StoredWood => storedWood;
    public int StoredStone => storedStone;
    public int StoredMetal => storedMetal;
    public bool UpkeepActive => upkeepActive;
    public bool RaidProtectionEnabled => raidProtectionEnabled;
    public int RaidStartUtcHour => raidStartUtcHour;
    public int RaidDurationHours => raidDurationHours;

    public bool IsRaidAllowedAt(Vector3 position)
    {
        if (Vector3.Distance(transform.position, position) > protectionRadius)
            return true;
        if (!raidProtectionEnabled) return true;

        DateTime utc = DateTime.UtcNow;
        int hour = utc.Hour;
        int start = Mathf.Clamp(raidStartUtcHour, 0, 23);
        int duration = Mathf.Clamp(raidDurationHours, 1, 24);
        int end = (start + duration) % 24;

        bool insideWindow = duration == 24 ||
            (start < end ? hour >= start && hour < end : hour >= start || hour < end);
        return insideWindow;
    }

    public void ConfigureOwner(string id)
    {
        if (IsSpawned && !IsServer) return;
        if (!string.IsNullOrWhiteSpace(id)) ownerId = id.Trim();
    }

    public bool AuthorizePlayer(string playerId)
    {
        if (IsSpawned && !IsServer) return false;
        if (string.IsNullOrWhiteSpace(playerId)) return false;
        playerId = playerId.Trim();
        if (playerId == ownerId) return true;
        if (authorizedPlayerIds.Contains(playerId)) return true;
        authorizedPlayerIds.Add(playerId);
        return true;
    }

    public bool RevokePlayer(string playerId)
    {
        if (IsSpawned && !IsServer) return false;
        if (string.IsNullOrWhiteSpace(playerId) || playerId == ownerId) return false;
        return authorizedPlayerIds.Remove(playerId.Trim());
    }

    public bool CanAccess(string playerId)
    {
        return !string.IsNullOrWhiteSpace(playerId) &&
            (playerId == ownerId || authorizedPlayerIds.Contains(playerId));
    }

    public bool IsBuildAllowed(Vector3 position, string builderId)
    {
        if (Vector3.Distance(transform.position, position) > protectionRadius) return true;
        return CanAccess(builderId);
    }

    public int DepositWood(Inventory inventory, int amount)
    {
        if (IsSpawned && !IsServer) return 0;
        int accepted = Mathf.Min(Mathf.Max(0, amount), Mathf.Max(0, 100000 - storedWood));
        if (inventory == null || accepted <= 0 || !inventory.Spend(ResourceNode.ResourceType.Wood, accepted)) return 0;
        storedWood += accepted;
        PublishNetworkState();
        return accepted;
    }

    public int DepositStone(Inventory inventory, int amount)
    {
        if (IsSpawned && !IsServer) return 0;
        int accepted = Mathf.Min(Mathf.Max(0, amount), Mathf.Max(0, 100000 - storedStone));
        if (inventory == null || accepted <= 0 || !inventory.Spend(ResourceNode.ResourceType.Stone, accepted)) return 0;
        storedStone += accepted;
        PublishNetworkState();
        return accepted;
    }

    public int DepositMetal(Inventory inventory, int amount)
    {
        if (IsSpawned && !IsServer) return 0;
        int accepted = Mathf.Min(Mathf.Max(0, amount), Mathf.Max(0, 100000 - storedMetal));
        if (inventory == null || accepted <= 0 || !inventory.Spend(ResourceNode.ResourceType.Metal, accepted)) return 0;
        storedMetal += accepted;
        PublishNetworkState();
        return accepted;
    }

    public int WithdrawWood(Inventory inventory, int amount)
    {
        if (IsSpawned && !IsServer) return 0;
        int moved = Mathf.Min(Mathf.Max(0, amount), storedWood);
        if (inventory == null || moved <= 0 || !inventory.Add(ResourceNode.ResourceType.Wood, moved)) return 0;
        storedWood -= moved;
        PublishNetworkState();
        return moved;
    }

    public int WithdrawStone(Inventory inventory, int amount)
    {
        if (IsSpawned && !IsServer) return 0;
        int moved = Mathf.Min(Mathf.Max(0, amount), storedStone);
        if (inventory == null || moved <= 0 || !inventory.Add(ResourceNode.ResourceType.Stone, moved)) return 0;
        storedStone -= moved;
        PublishNetworkState();
        return moved;
    }

    public int WithdrawMetal(Inventory inventory, int amount)
    {
        if (IsSpawned && !IsServer) return 0;
        int moved = Mathf.Min(Mathf.Max(0, amount), storedMetal);
        if (inventory == null || moved <= 0 || !inventory.Add(ResourceNode.ResourceType.Metal, moved)) return 0;
        storedMetal -= moved;
        PublishNetworkState();
        return moved;
    }

    private void Update()
    {
        if (IsSpawned && !IsServer) return;
        AdvanceUpkeepClock();
    }

    private void AdvanceUpkeepClock()
    {
        long now = DateTime.UtcNow.Ticks;
        if (lastClockUtcTicks <= 0)
        {
            lastClockUtcTicks = now;
            return;
        }

        double elapsed = (now - lastClockUtcTicks) / (double)TimeSpan.TicksPerSecond;
        lastClockUtcTicks = now;
        if (elapsed <= 0d) return;

        // Ограничиваем офлайн-догонку семью игровыми сутками за один запуск.
        upkeepTimer += (float)Math.Min(elapsed, 7d * 24d * 60d * 60d);
        int processed = 0;
        while (upkeepTimer >= Mathf.Max(60f, upkeepIntervalSeconds) && processed < MaxOfflineUpkeepCycles)
        {
            upkeepTimer -= Mathf.Max(60f, upkeepIntervalSeconds);
            ProcessUpkeepCycle();
            processed++;
        }
    }

    private void ProcessUpkeepCycle()
    {
        bool paid = storedWood >= woodPerCycle && storedStone >= stonePerCycle && storedMetal >= metalPerCycle;
        if (paid)
        {
            storedWood -= woodPerCycle;
            storedStone -= stonePerCycle;
            storedMetal -= metalPerCycle;
            upkeepActive = true;
            PublishNetworkState();
        }
        else
        {
            upkeepActive = false;
            PublishNetworkState();
            DamageProtectedStructures();
            Debug.LogWarning("SURVIVAK: шкаф территории — не хватает ресурсов на содержание базы. Прочность построек снижена.");
        }
    }

    private void DamageProtectedStructures()
    {
        if (decayDamagePerCycle <= 0f) return;
        CombatStructureHealth[] structures = FindObjectsByType<CombatStructureHealth>(FindObjectsSortMode.None);
        foreach (CombatStructureHealth structure in structures)
        {
            if (structure == null) continue;
            if (Vector3.Distance(transform.position, structure.transform.position) <= protectionRadius)
                structure.ApplyUpkeepDecay(decayDamagePerCycle);
        }
    }

    [Serializable] private class SaveData
    {
        public string ownerId;
        public float protectionRadius;
        public List<string> authorizedPlayerIds;
        public int storedWood;
        public int storedStone;
        public int storedMetal;
        public float upkeepTimer;
        public bool upkeepActive;
        public long lastClockUtcTicks;
        public int dataVersion;
        public bool raidProtectionEnabled;
        public int raidStartUtcHour;
        public int raidDurationHours;
    }

    public string SaveToJson()
    {
        return JsonUtility.ToJson(new SaveData
        {
            ownerId = ownerId,
            protectionRadius = protectionRadius,
            authorizedPlayerIds = authorizedPlayerIds,
            storedWood = storedWood,
            storedStone = storedStone,
            storedMetal = storedMetal,
            upkeepTimer = upkeepTimer,
            upkeepActive = upkeepActive,
            lastClockUtcTicks = lastClockUtcTicks > 0 ? lastClockUtcTicks : DateTime.UtcNow.Ticks,
            dataVersion = 1,
            raidProtectionEnabled = raidProtectionEnabled,
            raidStartUtcHour = raidStartUtcHour,
            raidDurationHours = raidDurationHours
        });
    }

    public void LoadFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data == null) return;
            ownerId = string.IsNullOrWhiteSpace(data.ownerId) ? ownerId : data.ownerId;
            protectionRadius = Mathf.Max(5f, data.protectionRadius);
            authorizedPlayerIds = data.authorizedPlayerIds ?? new List<string>();
            storedWood = Mathf.Max(0, data.storedWood);
            storedStone = Mathf.Max(0, data.storedStone);
            storedMetal = Mathf.Max(0, data.storedMetal);
            upkeepTimer = Mathf.Max(0f, data.upkeepTimer);
            upkeepActive = data.upkeepActive;
            lastClockUtcTicks = data.lastClockUtcTicks > 0 ? data.lastClockUtcTicks : DateTime.UtcNow.Ticks;
            if (data.dataVersion <= 0)
            {
                raidProtectionEnabled = true;
                raidStartUtcHour = 5;
                raidDurationHours = 15;
            }
            else
            {
                raidProtectionEnabled = data.raidProtectionEnabled;
                raidStartUtcHour = Mathf.Clamp(data.raidStartUtcHour, 0, 23);
                raidDurationHours = Mathf.Clamp(data.raidDurationHours, 1, 24);
            }
            PublishNetworkState();
        }
        catch (Exception e) { Debug.LogWarning("SURVIVAK: ошибка загрузки шкафа территории: " + e.Message); }
    }
}
