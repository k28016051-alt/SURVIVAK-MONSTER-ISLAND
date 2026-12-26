using UnityEngine;
using Unity.Netcode;
[DisallowMultipleComponent]
public class BearTaming : NetworkBehaviour
{
    [Header("Оглушение дубиной")]
    [SerializeField, Min(1f)] private float knockoutRequired = 100f;
    [SerializeField, Min(1f)] private float torporPerClubHit = 28f;
    [SerializeField, Min(1f)] private float knockoutDuration = 150f;
    [Header("Кормление")]
    [SerializeField] private InventoryItemData meatItem;
    [SerializeField] private InventoryItemData fishItem;
    [SerializeField, Min(1)] private int meatRequired = 8;
    [SerializeField] private CreatureAI creatureAI;
    [SerializeField] private PetCompanionController companion;
    [SerializeField] private bool tamed;
    private float torpor, knockoutUntil;
    private int meatFed;
    private Transform owner;
    private readonly NetworkVariable<bool> replicatedTamed = new NetworkVariable<bool>(false,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<int> replicatedFoodFed = new NetworkVariable<int>(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<float> replicatedTorpor = new NetworkVariable<float>(0f,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<float> replicatedKnockoutUntil = new NetworkVariable<float>(0f,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<ulong> replicatedOwnerClientId = new NetworkVariable<ulong>(ulong.MaxValue,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private float CurrentTime => IsSpawned && NetworkManager.Singleton != null
        ? (float)NetworkManager.Singleton.ServerTime.Time : Time.time;
    public bool IsKnockedOut => !IsTamed && CurrentTime < (IsSpawned ? replicatedKnockoutUntil.Value : knockoutUntil);
    public bool IsTamed => IsSpawned ? replicatedTamed.Value : tamed;
    public float KnockoutProgress => Mathf.Clamp01((IsSpawned ? replicatedTorpor.Value : torpor) / knockoutRequired);
    public float TamingProgress => Mathf.Clamp01((float)(IsSpawned ? replicatedFoodFed.Value : meatFed) / meatRequired);
    private void Awake()
    {
        if (creatureAI == null) creatureAI = GetComponent<CreatureAI>();
        if (companion == null) companion = GetComponent<PetCompanionController>();
    }
    public override void OnNetworkSpawn()
    {
        replicatedTamed.OnValueChanged += OnReplicatedTamedChanged;
        replicatedOwnerClientId.OnValueChanged += OnReplicatedOwnerChanged;
        if (IsServer)
        {
            replicatedTamed.Value = tamed;
            replicatedFoodFed.Value = meatFed;
            replicatedTorpor.Value = torpor;
            replicatedKnockoutUntil.Value = knockoutUntil;
            if (owner != null && owner.GetComponent<NetworkObject>() != null)
                replicatedOwnerClientId.Value = owner.GetComponent<NetworkObject>().OwnerClientId;
        }
        if (replicatedTamed.Value) ResolveReplicatedOwner();
    }

    public override void OnNetworkDespawn()
    {
        replicatedTamed.OnValueChanged -= OnReplicatedTamedChanged;
        replicatedOwnerClientId.OnValueChanged -= OnReplicatedOwnerChanged;
    }

    private void OnReplicatedTamedChanged(bool previous, bool current)
    {
        tamed = current;
        if (current) ResolveReplicatedOwner();
    }

    private void OnReplicatedOwnerChanged(ulong previous, ulong current)
    {
        if (current != ulong.MaxValue) ResolveReplicatedOwner();
    }

    private void ResolveReplicatedOwner()
    {
        if (!IsSpawned || !replicatedTamed.Value || replicatedOwnerClientId.Value == ulong.MaxValue) return;
        NetworkManager manager = NetworkManager.Singleton;
        if (manager == null || !manager.ConnectedClients.TryGetValue(replicatedOwnerClientId.Value, out NetworkClient client) ||
            client.PlayerObject == null) return;
        owner = client.PlayerObject.transform;
        if (companion != null) { companion.SetTamed(true); companion.Claim(owner); }
        if (creatureAI != null) creatureAI.enabled = true;
    }

    private void Update()
    {
        if (IsSpawned && !IsServer) return;
        if (IsTamed || torpor <= 0f || IsKnockedOut) return;
        torpor = Mathf.Max(0f, torpor - Time.deltaTime * 2f);
        if (IsSpawned) replicatedTorpor.Value = torpor;
    }
    public bool ApplyClubHit(float bluntDamage)
    {
        if ((IsSpawned && !IsServer) || IsTamed || bluntDamage <= 0f || IsKnockedOut) return false;
        torpor = Mathf.Min(knockoutRequired, torpor + bluntDamage * torporPerClubHit / 20f);
        if (torpor >= knockoutRequired)
        {
            knockoutUntil = CurrentTime + knockoutDuration;
            if (IsSpawned) replicatedKnockoutUntil.Value = knockoutUntil;
            if (creatureAI != null) creatureAI.enabled = false;
            Debug.Log("SURVIVAK: медведь оглушён. Дай ему мясо!");
        }
        if (IsSpawned) replicatedTorpor.Value = torpor;
        return true;
    }
    // Сервер вызывает этот метод после проверки дистанции и состояния игрока.
    public bool FeedFood(ItemInventory inventory, Transform player)
    {
        if ((IsSpawned && !IsServer) || IsTamed || !IsKnockedOut || inventory == null || player == null) return false;
        InventoryItemData food = meatItem != null && inventory.HasItem(meatItem, 1) ? meatItem :
            fishItem != null && inventory.HasItem(fishItem, 1) ? fishItem : null;
        if (food == null || !inventory.RemoveItem(food, 1)) return false;
        owner = player;
        meatFed++;
        if (IsSpawned) replicatedFoodFed.Value = meatFed;
        if (meatFed >= meatRequired)
        {
            tamed = true;
            if (IsSpawned)
            {
                replicatedTamed.Value = true;
                NetworkObject playerObject = player.GetComponent<NetworkObject>();
                if (playerObject != null) replicatedOwnerClientId.Value = playerObject.OwnerClientId;
            }
            if (companion != null) { companion.SetTamed(true); companion.Claim(owner); }
            PetSaveIdentity identity = GetComponent<PetSaveIdentity>();
            if (identity == null) identity = gameObject.AddComponent<PetSaveIdentity>();
            if (string.IsNullOrWhiteSpace(identity.PrefabKey)) identity.Configure("Bear");
            identity.BindOwner(owner);
            if (creatureAI != null) creatureAI.enabled = true;
            Debug.Log("SURVIVAK: медведь приручён!");
        }
        return true;
    }

    public bool FeedMeat(ItemInventory inventory, Transform player) => FeedFood(inventory, player);
    public void RestoreTamed(Transform player)
    {
        if ((IsSpawned && !IsServer) || !tamed || player == null) return;
        owner = player;
        if (IsSpawned)
        {
            replicatedTamed.Value = true;
            NetworkObject playerObject = player.GetComponent<NetworkObject>();
            if (playerObject != null) replicatedOwnerClientId.Value = playerObject.OwnerClientId;
        }
        if (companion != null) { companion.SetTamed(true); companion.Claim(player); }
    }
}