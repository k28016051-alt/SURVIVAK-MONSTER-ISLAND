using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
public class DinosaurTaming : NetworkBehaviour
{
    [SerializeField] private InventoryItemData preferredFood;
    [SerializeField,Min(1)] private int foodRequired=5;
    [SerializeField] private CreatureAI creatureAI;
    [SerializeField] private FlyingDragonMount mountController;
    [SerializeField] private bool tamed;
    [SerializeField] private CreatureProfile profile;
    [SerializeField] private DinosaurBreeding breeding;
    [SerializeField] private PetCompanionController companion;
    private int foodGiven;
    private readonly NetworkVariable<bool> networkTamed = new NetworkVariable<bool>(false,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<int> networkFoodGiven = new NetworkVariable<int>(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public bool IsTamed => IsSpawned ? networkTamed.Value : tamed;
    public int FoodGiven => IsSpawned ? networkFoodGiven.Value : foodGiven;

    public override void OnNetworkSpawn()
    {
        networkTamed.OnValueChanged += OnNetworkTamingChanged;
        networkFoodGiven.OnValueChanged += OnNetworkFoodChanged;
        if (IsServer) PublishNetworkTaming(); else ApplyNetworkTaming();
    }

    public override void OnNetworkDespawn()
    {
        networkTamed.OnValueChanged -= OnNetworkTamingChanged;
        networkFoodGiven.OnValueChanged -= OnNetworkFoodChanged;
    }

    private void OnNetworkTamingChanged(bool previous, bool current) { if (!IsServer) ApplyNetworkTaming(); }
    private void OnNetworkFoodChanged(int previous, int current) { if (!IsServer) foodGiven = current; }
    private void PublishNetworkTaming()
    {
        if (!IsServer || !IsSpawned) return;
        networkTamed.Value = tamed;
        networkFoodGiven.Value = foodGiven;
    }
    private void ApplyNetworkTaming()
    {
        tamed = networkTamed.Value;
        foodGiven = networkFoodGiven.Value;
        if (breeding != null) breeding.SetTamed(tamed);
        if (companion != null) companion.SetTamed(tamed);
        if (creatureAI != null && ((IsSpawned && !IsServer) || companion == null)) creatureAI.enabled = false;
    }

    private void Awake()
    {
        if(creatureAI==null)creatureAI=GetComponent<CreatureAI>();
        if(mountController==null)mountController=GetComponent<FlyingDragonMount>();
        if(breeding==null)breeding=GetComponent<DinosaurBreeding>();
        if(companion==null)companion=GetComponent<PetCompanionController>();
        if(breeding!=null)breeding.SetTamed(tamed);
        if(profile!=null){preferredFood=profile.preferredFood;foodRequired=profile.foodRequired;}
    }

    public bool Feed(ItemInventory inventory) { return Feed(inventory, null); }

    public bool Feed(ItemInventory inventory, Transform player)
    {
        NetworkManager network = NetworkManager.Singleton;
        if (network != null && network.IsListening && !network.IsServer) return false;
        if(tamed || inventory==null || preferredFood==null || !inventory.RemoveItem(preferredFood,1))return false;
        foodGiven++;
        PublishNetworkTaming();
        if(foodGiven>=foodRequired)
        {
            tamed=true;
            if(breeding!=null)breeding.SetTamed(true);
            if(companion!=null)
            {
                companion.SetTamed(true);
                if (player != null) companion.Claim(player);
            }
            if(creatureAI!=null && (companion==null || player==null))creatureAI.enabled=false;
            PetSaveIdentity saveIdentity = GetComponent<PetSaveIdentity>();
            if (saveIdentity == null) saveIdentity = gameObject.AddComponent<PetSaveIdentity>();
            if (string.IsNullOrWhiteSpace(saveIdentity.PrefabKey)) saveIdentity.Configure(gameObject.name);
            if (player != null) saveIdentity.BindOwner(player);
            PublishNetworkTaming();
            Debug.Log("SURVIVAK: существо приручено — "+name);
        }
        return true;
    }

    /// <summary>Вызывается только сервером после проверки дистанции и инвентаря.</summary>
    public bool ServerFeed(ItemInventory inventory, Transform player)
    {
        NetworkManager network = NetworkManager.Singleton;
        if (network != null && network.IsListening && !network.IsServer) return false;
        return Feed(inventory, player);
    }

    public void SetTamedForLoad()
    {
        if (IsSpawned && !IsServer) return;
        tamed = true;
        PublishNetworkTaming();
        if (breeding != null) breeding.SetTamed(true);
        if (companion != null) companion.SetTamed(true);
        if (creatureAI != null) creatureAI.enabled = false;
    }

    public void RestoreTamedOwner(Transform player)
    {
        if (!tamed || player == null) return;
        if (companion != null)
        {
            companion.SetTamed(true);
            companion.Claim(player);
        }
    }

    public bool TryMount(Transform player)
    {
        if(!tamed || mountController==null)return false;
        DinosaurEquipment equipment=GetComponent<DinosaurEquipment>();
        if(equipment!=null && !equipment.HasSaddle)return false;
        return mountController.Mount(player);
    }
}