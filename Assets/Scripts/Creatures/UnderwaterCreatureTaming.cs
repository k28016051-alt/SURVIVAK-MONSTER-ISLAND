using UnityEngine;
using Unity.Netcode;

/// <summary>Приручение водных существ кормлением рядом с ними под водой.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
public class UnderwaterCreatureTaming : NetworkBehaviour
{
    [Header("Приручение")]
    [SerializeField] private InventoryItemData preferredFood;
    [SerializeField, Min(1)] private int foodRequired = 5;
    [SerializeField] private bool isTamed;
    [SerializeField] private UnderwaterCreatureController creatureController;

    private int foodGiven;
    private Transform owner;
    private readonly NetworkVariable<bool> networkTamed = new NetworkVariable<bool>(false,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<int> networkFoodGiven = new NetworkVariable<int>(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<ulong> networkOwnerId = new NetworkVariable<ulong>(ulong.MaxValue,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public bool IsTamed => IsSpawned ? networkTamed.Value : isTamed;
    public bool IsOwnedBy(Transform player) => isTamed && owner != null && owner == player;
    public int FoodGiven => foodGiven;
    public int FoodRequired => foodRequired;
    public float TameProgress => foodRequired <= 0 ? 1f : Mathf.Clamp01((float)foodGiven / foodRequired);

    public override void OnNetworkSpawn()
    {
        networkTamed.OnValueChanged += OnNetworkStateChanged;
        networkFoodGiven.OnValueChanged += OnNetworkFoodChanged;
        networkOwnerId.OnValueChanged += OnNetworkOwnerChanged;
        if (IsServer) PublishNetworkState(); else ApplyNetworkState();
    }

    public override void OnNetworkDespawn()
    {
        networkTamed.OnValueChanged -= OnNetworkStateChanged;
        networkFoodGiven.OnValueChanged -= OnNetworkFoodChanged;
        networkOwnerId.OnValueChanged -= OnNetworkOwnerChanged;
    }

    private void OnNetworkStateChanged(bool previous, bool current) { if (!IsServer) ApplyNetworkState(); }
    private void OnNetworkFoodChanged(int previous, int current) { if (!IsServer) foodGiven = current; }
    private void OnNetworkOwnerChanged(ulong previous, ulong current) { if (!IsServer) ResolveNetworkOwner(); }
    private void PublishNetworkState()
    {
        if (!IsServer || !IsSpawned) return;
        networkTamed.Value = isTamed;
        networkFoodGiven.Value = foodGiven;
        NetworkObject playerObject = owner != null ? owner.GetComponent<NetworkObject>() : null;
        networkOwnerId.Value = playerObject != null ? playerObject.OwnerClientId : ulong.MaxValue;
    }
    private void ApplyNetworkState()
    {
        isTamed = networkTamed.Value;
        foodGiven = networkFoodGiven.Value;
        ResolveNetworkOwner();
        if (creatureController != null && isTamed)
        {
            creatureController.SetTamed(owner);
            if (!IsServer) creatureController.enabled = false;
        }
    }
    private void ResolveNetworkOwner()
    {
        if (IsServer) return;
        owner = null;
        NetworkManager manager = NetworkManager.Singleton;
        if (manager != null && networkOwnerId.Value != ulong.MaxValue &&
            manager.ConnectedClients.TryGetValue(networkOwnerId.Value, out NetworkClient client) &&
            client.PlayerObject != null)
            owner = client.PlayerObject.transform;
        if (creatureController != null && isTamed && owner != null)
        {
            creatureController.SetTamed(owner);
            creatureController.enabled = false;
        }
    }

    private void Awake()
    {
        if (creatureController == null)
            creatureController = GetComponent<UnderwaterCreatureController>();
        foodRequired = Mathf.Max(1, foodRequired);
        if (isTamed && creatureController != null)
            creatureController.SetTamed(owner);
    }

    /// <summary>Съедает одну единицу заданной еды и увеличивает прогресс приручения.</summary>
    public bool Feed(ItemInventory inventory, Transform player)
    {
        NetworkManager network = NetworkManager.Singleton;
        if (network != null && network.IsListening && !network.IsServer) return false;
        NetworkManager network = NetworkManager.Singleton;
        if (network != null && network.IsListening && !network.IsServer) return false;
        if (isTamed || inventory == null || player == null || preferredFood == null)
            return false;

        ThirdPersonPlayer swimmer = player.GetComponent<ThirdPersonPlayer>();
        if (swimmer == null || !swimmer.IsSwimming)
        {
            Debug.Log("SURVIVAK: подводное существо приручается только под водой.");
            return false;
        }

        if (Vector3.Distance(player.position, transform.position) > 4f)
        {
            Debug.Log("SURVIVAK: подплыви ближе к существу.");
            return false;
        }

        if (!inventory.RemoveItem(preferredFood, 1))
        {
            Debug.Log("SURVIVAK: нужна подходящая приманка: " + preferredFood.ItemName);
            return false;
        }

        foodGiven = Mathf.Min(foodRequired, foodGiven + 1);
        PublishNetworkState();
        Debug.Log("SURVIVAK: приручение " + name + " — " + foodGiven + "/" + foodRequired);

        if (foodGiven >= foodRequired)
        {
            isTamed = true;
            owner = player;
            if (creatureController != null)
                creatureController.SetTamed(owner);
            PetSaveIdentity saveIdentity = GetComponent<PetSaveIdentity>();
            if (saveIdentity == null) saveIdentity = gameObject.AddComponent<PetSaveIdentity>();
            if (string.IsNullOrWhiteSpace(saveIdentity.PrefabKey)) saveIdentity.Configure(gameObject.name);
            saveIdentity.BindOwner(player);
            PublishNetworkState();
            Debug.Log("SURVIVAK: подводное существо приручено — " + name);
        }
        return true;
    }

    public void SetTamedForLoad()
    {
        if (IsSpawned && !IsServer) return;
        isTamed = true;
        PublishNetworkState();
    }

    public bool Claim(Transform player)
    {
        if (IsSpawned && !IsServer) return false;
        if (!isTamed || player == null) return false;
        owner = player;
        if (creatureController != null) creatureController.SetTamed(owner);
        PublishNetworkState();
        return true;
    }
}
