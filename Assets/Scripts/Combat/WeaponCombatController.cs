using UnityEngine;

public class WeaponCombatController : MonoBehaviour
{
    [Header("Оружие")]
    [SerializeField] private Camera aimCamera;
    [SerializeField] private CombatItemData equippedItem;
    [SerializeField] private Transform muzzle;
    [SerializeField] private GameObject c4ChargePrefab;
    [SerializeField] private float c4FuseSeconds=4f;
    [SerializeField] private LayerMask hitMask=~0;
    private float nextUseTime;
    [SerializeField,Min(0f)] private float currentDurability;
    public float CurrentDurability=>currentDurability;
    public bool HasEquippedItem=>equippedItem!=null;

    public CombatItemData EquippedItem=>equippedItem;

    private void Awake(){if(aimCamera==null)aimCamera=Camera.main;}
    public bool Equip(CombatItemData item)
    {
        if(item==null || item.IsArmor)return false;
        equippedItem=item;
        currentDurability=item.Durability;
        return true;
    }

    // Экипирует оружие/инструмент из выбранного слота и тратит одну единицу.
    public bool EquipFromInventory(int slotIndex)
    {
        ItemInventory inventory=GetComponent<ItemInventory>();
        if(inventory==null)return false;
        ItemInventory.Slot slot=inventory.GetSlot(slotIndex);
        if(slot==null || slot.item==null || slot.item.CombatItem==null)return false;
        CombatItemData item=slot.item.CombatItem;
        if(item.IsArmor)
        {
            CombatArmor armor=GetComponent<CombatArmor>();
            if(armor==null || !armor.Equip(item))return false;
        }
        else
        {
            if(!Equip(item))return false;
        }
        return inventory.RemoveFromSlot(slotIndex,1);
    }

    public void EquipFromInventorySlot0(){EquipFromInventory(0);}
    public void EquipFromInventorySlot1(){EquipFromInventory(1);}
    public void EquipFromInventorySlot2(){EquipFromInventory(2);}
    public void EquipFromInventorySlot3(){EquipFromInventory(3);}

    // Подключить к мобильной кнопке «Использовать».
    public void UseEquipped()
    {
        if(equippedItem==null || Time.time<nextUseTime || aimCamera==null)return;
        nextUseTime=Time.time+equippedItem.Cooldown;
        if(equippedItem.ItemType==CombatItemType.C4){PlaceC4();return;}
        Ray ray=new Ray(aimCamera.transform.position,aimCamera.transform.forward);
        if(!Physics.Raycast(ray,out RaycastHit hit,equippedItem.Range,hitMask))return;

        if(equippedItem.ItemType==CombatItemType.Hatchet || equippedItem.ItemType==CombatItemType.Pickaxe)
        {
            ResourceNode node=hit.collider.GetComponentInParent<ResourceNode>();
            Inventory inventory=GetComponent<Inventory>();
            if(node!=null && inventory!=null)
            {
                int amount=node.Harvest();
                if(amount>0)inventory.Add(node.Type,amount);
                return;
            }
        }

        if(equippedItem.ItemType==CombatItemType.RPG)
        {
            Explode(hit.point);
            return;
        }

        ApplyHit(hit.collider,equippedItem.Damage);
    }

    private void ApplyHit(Collider hit,float damage)
    {
        CreatureAI creature=hit.GetComponentInParent<CreatureAI>();
        if(creature!=null){creature.TakeDamage(damage);return;}
        Health health=hit.GetComponentInParent<Health>();
        if(health!=null){health.TakeDamage(damage);return;}
        CombatStructureHealth structure=hit.GetComponentInParent<CombatStructureHealth>();
        if(structure!=null)structure.TakeDamage(damage,equippedItem);
    }

    private void Explode(Vector3 point)
    {
        float radius=Mathf.Max(1f,equippedItem.ExplosionRadius);
        Collider[] hits=Physics.OverlapSphere(point,radius);
        foreach(Collider hit in hits)
        {
            float distance=Vector3.Distance(point,hit.ClosestPoint(point));
            float scaled=equippedItem.Damage*Mathf.Clamp01(1f-distance/radius);
            if(scaled>0f)ApplyHit(hit,scaled);
        }
        GameObject effect=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        effect.name="SURVIVAK_Explosion_Visual";
        effect.transform.position=point;
        effect.transform.localScale=Vector3.one*radius*2f;
        Collider col=effect.GetComponent<Collider>();
        if(col!=null)Destroy(col);
        Renderer renderer=effect.GetComponent<Renderer>();
        if(renderer!=null)renderer.enabled=false;
        Destroy(effect,0.15f);
    }

    private void PlaceC4()
    {
        if(c4ChargePrefab==null || aimCamera==null)return;
        Ray ray=new Ray(aimCamera.transform.position,aimCamera.transform.forward);
        Vector3 position=aimCamera.transform.position+aimCamera.transform.forward*2f;
        if(Physics.Raycast(ray,out RaycastHit hit,equippedItem.Range,hitMask))position=hit.point;
        GameObject charge=Instantiate(c4ChargePrefab,position,Quaternion.identity);
        TimedCombatExplosive explosive=charge.GetComponent<TimedCombatExplosive>();
        if(explosive==null)explosive=charge.AddComponent<TimedCombatExplosive>();
        explosive.Initialize(equippedItem,c4FuseSeconds);
    }
}
