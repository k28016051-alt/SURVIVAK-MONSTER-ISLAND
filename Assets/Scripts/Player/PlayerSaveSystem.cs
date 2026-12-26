using UnityEngine;

public class PlayerSaveSystem : MonoBehaviour
{
    [SerializeField] private ItemInventory inventory;
    [SerializeField] private SurvivalNeeds needs;
    [SerializeField] private InventoryItemData[] itemCatalog;
    [SerializeField] private bool saveOnPause = true;\n    [SerializeField] private Health health;\n    [SerializeField] private bool savePosition = true;

    private const string InventoryKey="SURVIVAK_PLAYER_INVENTORY_V1";
    private const string HungerKey="SURVIVAK_HUNGER_V1";
    private const string ThirstKey="SURVIVAK_THIRST_V1";\n    private const string HealthKey="SURVIVAK_HEALTH_V1";\n    private const string PositionKey="SURVIVAK_POSITION_V1";

    private void Awake()
    {
        if(inventory==null) inventory=GetComponent<ItemInventory>();
        if(needs==null) needs=GetComponent<SurvivalNeeds>();\n        if(health==null) health=GetComponent<Health>();
    }

    private void Start() { Load(); }

    public void Save()
    {
        if(inventory!=null) PlayerPrefs.SetString(InventoryKey,inventory.SaveToJson());
        if(needs!=null)
        {
            PlayerPrefs.SetFloat(HungerKey,needs.Hunger);
            PlayerPrefs.SetFloat(ThirstKey,needs.Thirst);
        }
        if(health!=null) PlayerPrefs.SetFloat(HealthKey,health.CurrentHealth);\n        if(savePosition) PlayerPrefs.SetString(PositionKey, JsonUtility.ToJson(new SavedPosition(transform.position, transform.rotation)));\n        PlayerPrefs.Save();
    }

    public void Load()
    {
        if (itemCatalog == null || itemCatalog.Length == 0)
            itemCatalog = Resources.LoadAll<InventoryItemData>(string.Empty);

        if(inventory!=null && PlayerPrefs.HasKey(InventoryKey))
            inventory.LoadFromJson(PlayerPrefs.GetString(InventoryKey),itemCatalog);
        if(needs!=null && PlayerPrefs.HasKey(HungerKey))
            needs.SetNeeds(PlayerPrefs.GetFloat(HungerKey),PlayerPrefs.GetFloat(ThirstKey));
    }

    [System.Serializable] private class SavedPosition\n    {\n        public Vector3 position; public Quaternion rotation;\n        public SavedPosition(Vector3 p, Quaternion r) { position=p; rotation=r; }\n    }\n\n    private void OnApplicationPause(bool paused) { if(saveOnPause && paused) Save(); }
    private void OnApplicationQuit() { Save(); }
}