using UnityEngine;

public class ItemInventorySave : MonoBehaviour
{
    private const string SaveKey = "SURVIVAK_ITEM_INVENTORY_V1";

    [SerializeField] private ItemInventory inventory;
    [SerializeField] private InventoryItemData[] itemCatalog;

    private void Start()
    {
        if (inventory == null) inventory = GetComponent<ItemInventory>();
        if (inventory == null)
        {
            Debug.LogError("SURVIVAK: ItemInventorySave не нашёл ItemInventory.");
            enabled = false;
            return;
        }

        string saved = PlayerPrefs.GetString(SaveKey, "");
        if (!string.IsNullOrEmpty(saved))
            inventory.LoadFromJson(saved, itemCatalog);

        inventory.OnInventoryChanged += Save;
    }

    public void Save()
    {
        if (inventory == null) return;
        PlayerPrefs.SetString(SaveKey, inventory.SaveToJson());
        PlayerPrefs.Save();
    }

    public void DeleteSave()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) Save();
    }

    private void OnApplicationQuit()
    {
        Save();
    }

    private void OnDestroy()
    {
        if (inventory != null) inventory.OnInventoryChanged -= Save;
    }
}