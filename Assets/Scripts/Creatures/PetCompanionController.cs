using UnityEngine;

public class PetCompanionController : MonoBehaviour
{
    public enum Command { Follow, Stay, Defend, Gather }

    [Header("Питомец")]
    [SerializeField] private string petName="Питомец";
    [SerializeField] private bool isTamed;
    [SerializeField] private Transform owner;
    [SerializeField] private Command currentCommand=Command.Follow;
    [SerializeField] private CreatureAI creatureAI;
    [SerializeField] private PetProgression progression;
    [SerializeField] private DinosaurEquipment equipment;
    [SerializeField] private ResourceNode.ResourceType gatherResource=ResourceNode.ResourceType.Wood;

    public string PetName=>petName;
    public Command CurrentCommand=>currentCommand;
    public bool IsTamed=>isTamed;
    public bool IsOwnedBy(Transform player) => isTamed && owner != null && owner == player;

    private void Awake()
    {
        if(creatureAI==null)creatureAI=GetComponent<CreatureAI>();
        if(progression==null)progression=GetComponent<PetProgression>();
        if(equipment==null)equipment=GetComponent<DinosaurEquipment>();
    }

    public void SetTamed(bool value){isTamed=value;}

    public bool Claim(Transform player)
    {
        if(!isTamed || player==null)return false;
        owner=player;
        if(creatureAI!=null)creatureAI.enabled=true;
        SetCommand(Command.Follow);
        return true;
    }

    public bool SetPetName(string newName)
    {
        if(!isTamed || string.IsNullOrWhiteSpace(newName))return false;
        petName=newName.Trim();
        return true;
    }

    public bool SetCommand(Command command)
    {
        if(!isTamed || owner==null)return false;
        currentCommand=command;
        if(creatureAI!=null)creatureAI.ConfigureCompanion(owner,command);
        if(equipment!=null)
        {
            if(command==Command.Gather)equipment.BeginGathering(owner,gatherResource);
            else equipment.StopGathering();
        }
        return true;
    }

    public void RestoreSavedCommand(Command command)
    {
        if (!isTamed || owner == null) return;
        SetCommand(command);
    }

    public bool AddExperience(float amount)
    {
        return isTamed && progression!=null && progression.AddExperience(amount);
    }

    public bool UpgradeHealth(){return isTamed && progression!=null && progression.UpgradeHealth();}
    public bool UpgradeDamage(){return isTamed && progression!=null && progression.UpgradeDamage();}
    public bool UpgradeSpeed(){return isTamed && progression!=null && progression.UpgradeSpeed();}

    public bool SetGatherResource(ResourceNode.ResourceType resource)
    {
        if(!isTamed || equipment==null)return false;
        gatherResource=resource;
        if(currentCommand==Command.Gather && owner!=null)equipment.BeginGathering(owner,gatherResource);
        return true;
    }

    public bool CollectCargoToOwner()
    {
        return isTamed && equipment!=null && owner!=null && equipment.TransferCargoTo(owner.GetComponent<Inventory>());
    }

    public bool EquipArmor(float damageReduction){return isTamed && equipment!=null && equipment.EquipArmor(damageReduction);}
    public bool InstallSaddle(){return isTamed && equipment!=null && equipment.InstallSaddle();}

    public bool EquipItemFromInventory(ItemInventory inventory,InventoryItemData item)
    {
        if(!isTamed || equipment==null || inventory==null || item==null ||
            item.DinosaurEquipmentType==DinosaurEquipmentItemType.None || !inventory.HasItem(item,1))return false;
        bool equipped=false;
        if(item.DinosaurEquipmentType==DinosaurEquipmentItemType.Saddle)
            equipped=equipment.InstallSaddle();
        else if(item.DinosaurEquipmentType==DinosaurEquipmentItemType.Armor)
            equipped=equipment.EquipArmor(item.ArmorDamageReduction,item.ArmorDurability);
        if(equipped)inventory.RemoveItem(item,1);
        return equipped;
    }

    public bool RepairArmor(float durabilityAmount)
    {
        return isTamed && equipment!=null && equipment.RepairArmor(durabilityAmount);
    }
}