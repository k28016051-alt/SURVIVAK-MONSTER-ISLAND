using UnityEngine;
[DisallowMultipleComponent]
public class BearTaming : MonoBehaviour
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
    public bool IsKnockedOut => !tamed && Time.time < knockoutUntil;
    public bool IsTamed => tamed;
    public float KnockoutProgress => Mathf.Clamp01(torpor / knockoutRequired);
    public float TamingProgress => Mathf.Clamp01((float)meatFed / meatRequired);
    private void Awake()
    {
        if (creatureAI == null) creatureAI = GetComponent<CreatureAI>();
        if (companion == null) companion = GetComponent<PetCompanionController>();
    }
    private void Update()
    {
        if (tamed || torpor <= 0f || IsKnockedOut) return;
        torpor = Mathf.Max(0f, torpor - Time.deltaTime * 2f);
    }
    public bool ApplyClubHit(float bluntDamage)
    {
        if (tamed || bluntDamage <= 0f || IsKnockedOut) return false;
        torpor = Mathf.Min(knockoutRequired, torpor + bluntDamage * torporPerClubHit / 20f);
        if (torpor >= knockoutRequired)
        {
            knockoutUntil = Time.time + knockoutDuration;
            if (creatureAI != null) creatureAI.enabled = false;
            Debug.Log("SURVIVAK: медведь оглушён. Дай ему мясо!");
        }
        return true;
    }
    // Сервер вызывает этот метод после проверки дистанции и состояния игрока.
    public bool FeedFood(ItemInventory inventory, Transform player)
    {
        if (tamed || !IsKnockedOut || inventory == null || player == null) return false;
        InventoryItemData food = meatItem != null && inventory.HasItem(meatItem, 1) ? meatItem :
            fishItem != null && inventory.HasItem(fishItem, 1) ? fishItem : null;
        if (food == null || !inventory.RemoveItem(food, 1)) return false;
        owner = player;
        meatFed++;
        if (meatFed >= meatRequired)
        {
            tamed = true;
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
        if (!tamed || player == null) return;
        owner = player;
        if (companion != null) { companion.SetTamed(true); companion.Claim(player); }
    }
}