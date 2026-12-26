using UnityEngine;

public class DinosaurTaming : MonoBehaviour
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

    public bool IsTamed=>tamed;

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
        if(tamed || inventory==null || preferredFood==null || !inventory.RemoveItem(preferredFood,1))return false;
        foodGiven++;
        if(foodGiven>=foodRequired)
        {
            tamed=true;
            if(breeding!=null)breeding.SetTamed(true);
            if(companion!=null)companion.SetTamed(true);
            if(creatureAI!=null)creatureAI.enabled=false;
            PetSaveIdentity saveIdentity = GetComponent<PetSaveIdentity>();
            if (saveIdentity == null) saveIdentity = gameObject.AddComponent<PetSaveIdentity>();
            if (string.IsNullOrWhiteSpace(saveIdentity.PrefabKey)) saveIdentity.Configure(gameObject.name);
            if (player != null) saveIdentity.BindOwner(player);
            Debug.Log("SURVIVAK: существо приручено — "+name);
        }
        return true;
    }

    public void SetTamedForLoad()
    {
        tamed = true;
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