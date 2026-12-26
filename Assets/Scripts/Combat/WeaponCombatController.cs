using System.Collections;
using UnityEngine;
public class WeaponCombatController : MonoBehaviour
{
[Header("Оружие")]
[SerializeField] private Camera aimCamera;
[SerializeField] private CombatItemData equippedItem;
[SerializeField] private Transform muzzle;
[SerializeField] private GameObject rocketPrefab;
[SerializeField] private GameObject c4ChargePrefab;
[SerializeField] private float c4FuseSeconds=4f;
[SerializeField] private LayerMask hitMask=~0;
[SerializeField,Min(0f)] private float currentDurability;
[SerializeField,Min(0)] private int currentAmmo;
private float nextUseTime;
private bool reloading;
private WeaponVisualFeedback visualFeedback;
public float CurrentDurability=>currentDurability;
public bool HasEquippedItem=>equippedItem!=null;
public CombatItemData EquippedItem=>equippedItem;
public int CurrentAmmo=>currentAmmo;
public int MagazineSize=>equippedItem!=null?equippedItem.MagazineSize:0;
public bool IsReloading=>reloading;
public int ReserveAmmo
{
get { ItemInventory inv=GetComponent<ItemInventory>(); return equippedItem!=null && equippedItem.AmmoInventoryItem!=null && inv!=null?inv.CountItem(equippedItem.AmmoInventoryItem):0; }
}
private void Awake(){if(aimCamera==null)aimCamera=Camera.main;visualFeedback=GetComponent<WeaponVisualFeedback>();}
public bool Equip(CombatItemData item)
{
if(item==null || item.IsArmor)return false;
equippedItem=item;currentDurability=item.Durability;
currentAmmo=item.UsesAmmo?item.MagazineSize:0;reloading=false;return true;
}
public bool EquipFromInventory(int slotIndex)
{
ItemInventory inv=GetComponent<ItemInventory>();if(inv==null)return false;
ItemInventory.Slot slot=inv.GetSlot(slotIndex);
if(slot==null || slot.item==null || slot.item.CombatItem==null)return false;
CombatItemData item=slot.item.CombatItem;
if(item.IsArmor){CombatArmor a=GetComponent<CombatArmor>();if(a==null || !a.Equip(item))return false;}
else if(!Equip(item))return false;
return inv.RemoveFromSlot(slotIndex,1);
}
public void EquipFromInventorySlot0(){EquipFromInventory(0);}
public void EquipFromInventorySlot1(){EquipFromInventory(1);}
public void EquipFromInventorySlot2(){EquipFromInventory(2);}
public void EquipFromInventorySlot3(){EquipFromInventory(3);}
public void UseEquipped()
{
if(equippedItem==null || reloading || Time.time<nextUseTime || currentDurability<=0f || aimCamera==null)return;
if(equippedItem.UsesAmmo && currentAmmo<=0){Debug.Log("Нет патронов. Нажми ПЕРЕЗАРЯДКА.");return;}
nextUseTime=Time.time+equippedItem.Cooldown;
if(equippedItem.ItemType==CombatItemType.C4)
{
if(c4ChargePrefab==null)return;PlaceC4();if(visualFeedback!=null)visualFeedback.PlayShot();SpendDurability();return;
}
if(equippedItem.ItemType==CombatItemType.RPG)
{
if(!equippedItem.UsesAmmo || rocketPrefab==null)return;
Vector3 dir=aimCamera.transform.forward;
Vector3 spawn=muzzle!=null?muzzle.position:aimCamera.transform.position+dir*.8f;
GameObject rocket=Instantiate(rocketPrefab,spawn,Quaternion.LookRotation(dir));
RocketProjectile projectile=rocket.GetComponent<RocketProjectile>();
if(projectile==null)projectile=rocket.AddComponent<RocketProjectile>();
projectile.Launch(equippedItem,gameObject,dir);
if(visualFeedback!=null)visualFeedback.PlayShot();
currentAmmo--;SpendDurability();return;
}
Ray ray=new Ray(aimCamera.transform.position,aimCamera.transform.forward);
if(!Physics.Raycast(ray,out RaycastHit hit,equippedItem.Range,hitMask))return;
if(equippedItem.ItemType==CombatItemType.Hatchet || equippedItem.ItemType==CombatItemType.Pickaxe)
{
ResourceNode node=hit.collider.GetComponentInParent<ResourceNode>();
Inventory inv=GetComponent<Inventory>();
if(node!=null && inv!=null){int amount=node.Harvest();if(amount>0){inv.Add(node.Type,amount);SpendDurability();}return;}
}
ApplyHit(hit.collider,equippedItem.Damage);
if(visualFeedback!=null){visualFeedback.PlayShot();visualFeedback.PlayImpact(hit.point);}
if(equippedItem.UsesAmmo)currentAmmo--;
SpendDurability();
}
public void ReloadEquipped()
{
if(equippedItem==null || !equippedItem.UsesAmmo || reloading || currentAmmo>=equippedItem.MagazineSize)return;
ItemInventory inv=GetComponent<ItemInventory>();
if(inv==null || equippedItem.AmmoInventoryItem==null || !inv.HasItem(equippedItem.AmmoInventoryItem,1))return;
if(visualFeedback!=null)visualFeedback.PlayReload();
StartCoroutine(ReloadRoutine());
}
private IEnumerator ReloadRoutine()
{
reloading=true;yield return new WaitForSeconds(equippedItem.ReloadTime);
if(equippedItem!=null && equippedItem.AmmoInventoryItem!=null)
{
ItemInventory inv=GetComponent<ItemInventory>();
int needed=equippedItem.MagazineSize-currentAmmo;
int available=inv!=null?inv.CountItem(equippedItem.AmmoInventoryItem):0;
int load=Mathf.Min(needed,available);
if(load>0 && inv.RemoveItem(equippedItem.AmmoInventoryItem,load))currentAmmo+=load;
}
reloading=false;
}
private void SpendDurability(){currentDurability=Mathf.Max(0f,currentDurability-1f);}
private void ApplyHit(Collider hit,float damage)
{
CreatureAI creature=hit.GetComponentInParent<CreatureAI>();
if(creature!=null){creature.TakeDamage(damage);return;}
Health health=hit.GetComponentInParent<Health>();
if(health!=null){health.TakeDamage(damage);return;}
CombatStructureHealth structure=hit.GetComponentInParent<CombatStructureHealth>();
if(structure!=null)structure.TakeDamage(damage,equippedItem);
}
private void PlaceC4()
{
Ray ray=new Ray(aimCamera.transform.position,aimCamera.transform.forward);
Vector3 pos=aimCamera.transform.position+aimCamera.transform.forward*2f;
if(Physics.Raycast(ray,out RaycastHit hit,equippedItem.Range,hitMask))pos=hit.point;
GameObject charge=Instantiate(c4ChargePrefab,pos,Quaternion.identity);
TimedCombatExplosive explosive=charge.GetComponent<TimedCombatExplosive>();
if(explosive==null)explosive=charge.AddComponent<TimedCombatExplosive>();
explosive.Initialize(equippedItem,c4FuseSeconds);
}
}