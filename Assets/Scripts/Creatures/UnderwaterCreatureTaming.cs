using UnityEngine;
using Unity.Netcode;

/// <summary>Приручение водных существ кормлением рядом с ними под водой.</summary>
[DisallowMultipleComponent]
public class UnderwaterCreatureTaming : MonoBehaviour
{
    [Header("Приручение")]
    [SerializeField] private InventoryItemData preferredFood;
    [SerializeField, Min(1)] private int foodRequired = 5;
    [SerializeField] private bool isTamed;
    [SerializeField] private UnderwaterCreatureController creatureController;

    private int foodGiven;
    private Transform owner;

    public bool IsTamed => isTamed;
    public bool IsOwnedBy(Transform player) => isTamed && owner != null && owner == player;
    public int FoodGiven => foodGiven;
    public int FoodRequired => foodRequired;
    public float TameProgress => foodRequired <= 0 ? 1f : Mathf.Clamp01((float)foodGiven / foodRequired);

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
            Debug.Log("SURVIVAK: подводное существо приручено — " + name);
        }
        return true;
    }

    public void SetTamedForLoad()
    {
        isTamed = true;
    }

    public bool Claim(Transform player)
    {
        if (!isTamed || player == null) return false;
        owner = player;
        if (creatureController != null) creatureController.SetTamed(owner);
        return true;
    }
}
