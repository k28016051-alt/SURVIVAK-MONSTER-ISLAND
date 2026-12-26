using System;
using UnityEngine;

public class DinosaurEquipment : MonoBehaviour
{
    [Serializable] public class CargoStack
    {
        public ResourceNode.ResourceType resource;
        public int amount;
    }

    [Header("Седло и броня")]
    [SerializeField] private bool hasSaddle;
    [SerializeField,Range(0f,.8f)] private float armorDamageReduction;
    [SerializeField] private bool armorEquipped;
    [SerializeField,Min(0f)] private float armorDurability;
    [SerializeField,Min(1f)] private float armorMaxDurability;

    [Header("Груз")]
    [SerializeField,Min(1)] private int cargoCapacity=100;
    [SerializeField] private CargoStack[] cargo=new CargoStack[6];

    [Header("Автосбор")]
    [SerializeField] private float searchRadius=12f;
    [SerializeField] private float harvestInterval=1.5f;
    [SerializeField] private float harvestDistance=2.2f;

    private Transform owner;
    private ResourceNode.ResourceType targetResource;
    private bool gathering;
    private float nextHarvestTime;

    public bool HasSaddle=>hasSaddle;
    public bool HasArmor=>armorEquipped;
    public float ArmorDamageReduction=>armorEquipped && armorDurability>0?armorDamageReduction:0f;
    public float ArmorDurability=>armorDurability;
    public float ArmorMaxDurability=>armorMaxDurability;
    public int CargoUsed
    {
        get { int total=0; if(cargo!=null)foreach(CargoStack s in cargo)if(s!=null)total+=s.amount; return total; }
    }
    public int CargoCapacity=>cargoCapacity;

    private void Awake()
    {
        if(cargo==null || cargo.Length!=6)Array.Resize(ref cargo,6);
        for(int i=0;i<cargo.Length;i++)if(cargo[i]==null)cargo[i]=new CargoStack{resource=(ResourceNode.ResourceType)i};
    }

    public bool InstallSaddle(){if(hasSaddle)return false;hasSaddle=true;return true;}

    // Значение 0.25 означает, что броня уменьшает входящий урон на 25%.
    public bool EquipArmor(float damageReduction)
    {
        return EquipArmor(damageReduction,100f);
    }

    public bool EquipArmor(float damageReduction,float durability)
    {
        if(damageReduction<=0 || durability<=0)return false;
        armorDamageReduction=Mathf.Clamp(damageReduction,0f,.8f);
        armorMaxDurability=durability;
        armorDurability=durability;
        armorEquipped=true;
        return true;
    }

    public float AbsorbDamage(float incomingDamage)
    {
        if(!armorEquipped || armorDurability<=0 || incomingDamage<=0)return incomingDamage;
        float absorbed=incomingDamage*armorDamageReduction;
        armorDurability=Mathf.Max(0f,armorDurability-absorbed);
        if(armorDurability<=0)
        {
            armorEquipped=false;
            Debug.Log("SURVIVAK: броня динозавра сломалась. Её можно починить.");
        }
        return incomingDamage-absorbed;
    }

    public bool RepairArmor(float durabilityAmount)
    {
        if(durabilityAmount<=0 || armorMaxDurability<=0 || armorDamageReduction<=0)return false;
        armorDurability=Mathf.Min(armorMaxDurability,armorDurability+durabilityAmount);
        armorEquipped=armorDurability>0;
        return armorEquipped;
    }

    public void BeginGathering(Transform petOwner,ResourceNode.ResourceType resource)
    {
        if(petOwner==null)return;
        owner=petOwner;
        targetResource=resource;
        gathering=true;
        nextHarvestTime=Time.time;
    }

    public void StopGathering(){gathering=false;}

    private void Update()
    {
        if(!gathering || owner==null)return;
        if(CargoUsed>=cargoCapacity){gathering=false;return;}
        if(Time.time<nextHarvestTime)return;
        nextHarvestTime=Time.time+harvestInterval;

        ResourceNode node=FindNearestNode();
        if(node==null)return;
        float distance=Vector3.Distance(transform.position,node.transform.position);
        if(distance>harvestDistance)
        {
            Vector3 direction=node.transform.position-transform.position;
            direction.y=0;
            if(direction.sqrMagnitude>.01f)
            {
                transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(direction.normalized),Time.deltaTime*4f);
                transform.position+=direction.normalized*2f*Time.deltaTime;
            }
            return;
        }

        int amount=node.Harvest();
        if(amount>0)AddCargo(node.Type,amount);
    }

    private ResourceNode FindNearestNode()
    {
        ResourceNode[] nodes=FindObjectsOfType<ResourceNode>();
        ResourceNode best=null;
        float bestDistance=searchRadius;
        foreach(ResourceNode node in nodes)
        {
            if(node==null || !node.gameObject.activeInHierarchy || node.Type!=targetResource || node.AmountRemaining<=0)continue;
            float d=Vector3.Distance(transform.position,node.transform.position);
            if(d<=bestDistance){bestDistance=d;best=node;}
        }
        return best;
    }

    private void AddCargo(ResourceNode.ResourceType resource,int amount)
    {
        int index=(int)resource;
        if(index<0 || index>=cargo.Length)return;
        int free=cargoCapacity-CargoUsed;
        cargo[index].amount+=Mathf.Min(amount,free);
    }

    public int GetCargo(ResourceNode.ResourceType resource)
    {
        int index=(int)resource;
        return index>=0 && index<cargo.Length && cargo[index]!=null?cargo[index].amount:0;
    }

    public bool TransferCargoTo(Inventory inventory)
    {
        if(inventory==null)return false;
        bool transferred=false;
        for(int i=0;i<cargo.Length;i++)
        {
            if(cargo[i]==null || cargo[i].amount<=0)continue;
            if(inventory.Add(cargo[i].resource,cargo[i].amount))
            {
                cargo[i].amount=0;
                transferred=true;
            }
        }
        return transferred;
    }

    [Serializable] private class EquipmentSaveData
    {
        public bool hasSaddle; public float armorDamageReduction; public bool armorEquipped;
        public float armorDurability; public float armorMaxDurability; public int cargoCapacity;
        public CargoStack[] cargo;
    }

    public string SaveToJson()
    {
        return JsonUtility.ToJson(new EquipmentSaveData {
            hasSaddle = hasSaddle, armorDamageReduction = armorDamageReduction,
            armorEquipped = armorEquipped, armorDurability = armorDurability,
            armorMaxDurability = armorMaxDurability, cargoCapacity = cargoCapacity, cargo = cargo
        });
    }

    public void LoadFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            EquipmentSaveData data = JsonUtility.FromJson<EquipmentSaveData>(json);
            if (data == null) return;
            hasSaddle = data.hasSaddle;
            armorDamageReduction = Mathf.Clamp(data.armorDamageReduction, 0f, .8f);
            armorMaxDurability = Mathf.Max(0f, data.armorMaxDurability);
            armorDurability = Mathf.Clamp(data.armorDurability, 0f, armorMaxDurability);
            armorEquipped = data.armorEquipped && armorDurability > 0f;
            if (data.cargo != null)
            {
                cargo = new CargoStack[6];
                for (int i = 0; i < cargo.Length; i++)
                {
                    if (i < data.cargo.Length && data.cargo[i] != null)
                        cargo[i] = new CargoStack { resource = data.cargo[i].resource, amount = Mathf.Max(0, data.cargo[i].amount) };
                    else cargo[i] = new CargoStack { resource = (ResourceNode.ResourceType)i };
                }
            }
        }
        catch (Exception e) { Debug.LogWarning("SURVIVAK: ошибка загрузки экипировки динозавра: " + e.Message); }
    }
}
