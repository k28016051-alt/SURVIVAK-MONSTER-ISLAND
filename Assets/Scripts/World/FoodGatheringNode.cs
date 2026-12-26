using UnityEngine;

public class FoodGatheringNode : MonoBehaviour
{
    [SerializeField] private InventoryItemData foodItem;
    [SerializeField,Min(1)] private int amountPerHarvest=1;
    [SerializeField,Min(1)] private int harvestsRemaining=5;
    [SerializeField] private float respawnSeconds=180f;

    private int maximumHarvests;

    private void Awake() { maximumHarvests = harvestsRemaining; }

    public bool Harvest(ItemInventory inventory)
    {
        if(inventory==null || foodItem==null || harvestsRemaining<=0) return false;
        int left=inventory.AddItem(foodItem,amountPerHarvest);
        if(left>0)
        {
            int added=amountPerHarvest-left;
            if(added>0) inventory.RemoveItem(foodItem,added);
            return false;
        }
        harvestsRemaining--;
        if(harvestsRemaining<=0) StartCoroutine(RespawnRoutine());
        return true;
    }

    private System.Collections.IEnumerator RespawnRoutine()
    {
        Collider[] colliders=GetComponentsInChildren<Collider>();
        Renderer[] renderers=GetComponentsInChildren<Renderer>();
        foreach(Collider c in colliders) c.enabled=false;
        foreach(Renderer r in renderers) r.enabled=false;
        yield return new WaitForSeconds(respawnSeconds);
        harvestsRemaining=maximumHarvests;
        foreach(Collider c in colliders) if(c!=null)c.enabled=true;
        foreach(Renderer r in renderers) if(r!=null)r.enabled=true;
    }
}