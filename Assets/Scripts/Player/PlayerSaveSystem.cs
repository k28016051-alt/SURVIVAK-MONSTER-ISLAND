using UnityEngine;

public class PlayerSaveSystem : MonoBehaviour
{
    [SerializeField] private ItemInventory inventory;
    [SerializeField] private SurvivalNeeds needs;
    [SerializeField] private InventoryItemData[] itemCatalog;
    [SerializeField] private bool saveOnPause = true;
    [SerializeField] private Health health;
    [SerializeField] private bool savePosition = true;

    private const string InventoryKey = "SURVIVAK_PLAYER_INVENTORY_V1";
    private const string HungerKey = "SURVIVAK_HUNGER_V1";
    private const string ThirstKey = "SURVIVAK_THIRST_V1";
    private const string HealthKey = "SURVIVAK_HEALTH_V1";
    private const string PositionKey = "SURVIVAK_POSITION_V1";

    private void Awake()
    {
        if (inventory == null) inventory = GetComponent<ItemInventory>();
        if (needs == null) needs = GetComponent<SurvivalNeeds>();
        if (health == null) health = GetComponent<Health>();
    }

    private void Start() { Load(); }

    public void Save()
    {
        if (inventory != null) PlayerPrefs.SetString(InventoryKey, inventory.SaveToJson());
        if (needs != null)
        {
            PlayerPrefs.SetFloat(HungerKey, needs.Hunger);
            PlayerPrefs.SetFloat(ThirstKey, needs.Thirst);
        }
        if (health != null) PlayerPrefs.SetFloat(HealthKey, health.CurrentHealth);
        if (savePosition)
            PlayerPrefs.SetString(PositionKey, JsonUtility.ToJson(new SavedPosition(transform.position, transform.rotation)));
        PlayerPrefs.Save();
    }

    public void Load()
    {
        if (itemCatalog == null || itemCatalog.Length == 0)
            itemCatalog = Resources.LoadAll<InventoryItemData>(string.Empty);

        if (inventory != null && PlayerPrefs.HasKey(InventoryKey))
            inventory.LoadFromJson(PlayerPrefs.GetString(InventoryKey), itemCatalog);

        if (needs != null && PlayerPrefs.HasKey(HungerKey))
            needs.SetNeeds(PlayerPrefs.GetFloat(HungerKey), PlayerPrefs.GetFloat(ThirstKey));

        if (health != null && PlayerPrefs.HasKey(HealthKey))
            health.SetHealthForLoad(PlayerPrefs.GetFloat(HealthKey));

        if (savePosition && PlayerPrefs.HasKey(PositionKey))
        {
            try
            {
                SavedPosition saved = JsonUtility.FromJson<SavedPosition>(PlayerPrefs.GetString(PositionKey));
                CharacterController controller = GetComponent<CharacterController>();
                if (controller != null) controller.enabled = false;
                transform.SetPositionAndRotation(saved.position, saved.rotation);
                if (controller != null) controller.enabled = true;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("SURVIVAK: не удалось загрузить позицию: " + exception.Message);
            }
        }
    }

    [System.Serializable]
    private class SavedPosition
    {
        public Vector3 position;
        public Quaternion rotation;

        public SavedPosition(Vector3 savedPosition, Quaternion savedRotation)
        {
            position = savedPosition;
            rotation = savedRotation;
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (saveOnPause && paused) Save();
    }

    private void OnApplicationQuit() { Save(); }
}