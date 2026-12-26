using UnityEngine;
using UnityEngine.UI;
public class MobileCombatPanel : MonoBehaviour
{
[SerializeField] private ItemInventory inventory;
[SerializeField] private WeaponCombatController combat;
[SerializeField] private CombatArmor armor;
[SerializeField] private bool createCanvasAutomatically=true;
[SerializeField,Min(.1f)] private float refreshInterval=.25f;
private Text weaponStatus,armorStatus,ammoStatus;
private GameObject canvasObject;
private Text[] quickSlotLabels=new Text[4];
private float refreshTimer;
private void Awake(){if(inventory==null)inventory=GetComponent<ItemInventory>();if(combat==null)combat=GetComponent<WeaponCombatController>();if(armor==null)armor=GetComponent<CombatArmor>();}
private void Start(){Unity.Netcode.NetworkObject n=GetComponent<Unity.Netcode.NetworkObject>();if(n!=null&&n.IsSpawned&&!n.IsOwner)return;if(createCanvasAutomatically)BuildPanel();Refresh();}
private void Update(){Unity.Netcode.NetworkObject n=GetComponent<Unity.Netcode.NetworkObject>();if(n!=null&&n.IsSpawned&&!n.IsOwner)return;if(n==null&&Unity.Netcode.NetworkManager.Singleton!=null&&Unity.Netcode.NetworkManager.Singleton.IsClient&&canvasObject!=null)canvasObject.SetActive(false);refreshTimer+=Time.unscaledDeltaTime;if(refreshTimer>=refreshInterval){refreshTimer=0;Refresh();}}
private void BuildPanel()
{
GameObject co=new GameObject("SURVIVAK_CombatCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
canvasObject=co;
Canvas c=co.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=120;
CanvasScaler cs=co.GetComponent<CanvasScaler>();cs.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;cs.referenceResolution=new Vector2(1920,1080);cs.matchWidthOrHeight=.5f;
GameObject p=new GameObject("CombatPanel",typeof(RectTransform),typeof(Image));p.transform.SetParent(co.transform,false);
RectTransform pr=p.GetComponent<RectTransform>();pr.anchorMin=new Vector2(1,0);pr.anchorMax=new Vector2(1,0);pr.pivot=new Vector2(1,0);pr.anchoredPosition=new Vector2(-24,24);pr.sizeDelta=new Vector2(390,390);
p.GetComponent<Image>().color=new Color(.025f,.035f,.05f,.84f);
weaponStatus=Text(p.transform,"ОРУЖИЕ: нет",new Vector2(0,165),new Vector2(360,34),18);
armorStatus=Text(p.transform,"БРОНЯ: нет",new Vector2(0,132),new Vector2(360,30),15);
ammoStatus=Text(p.transform,"ПАТРОНЫ: -",new Vector2(0,100),new Vector2(360,30),16);
for(int i=0;i<4;i++){int index=i;Button b=ButtonAt(p.transform,"Слот "+(i+1),new Vector2(i%2==0?-92:92,i<2?42:-30),new Vector2(170,62),()=>EquipSlot(index));quickSlotLabels[i]=b.GetComponentInChildren<Text>();}
ButtonAt(p.transform,"ПЕРЕЗАРЯДКА",new Vector2(0,-105),new Vector2(170,54),Reload);
ButtonAt(p.transform,"АТАКА / ИСПОЛЬЗОВАТЬ",new Vector2(0,-166),new Vector2(350,54),UseEquipped);
}
private Text Text(Transform parent,string value,Vector2 pos,Vector2 size,int font)
{
GameObject go=new GameObject("StatusText",typeof(RectTransform),typeof(UnityEngine.UI.Text));go.transform.SetParent(parent,false);
RectTransform r=go.GetComponent<RectTransform>();r.anchoredPosition=pos;r.sizeDelta=size;
Text t=go.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("Arial.ttf");t.fontSize=font;t.alignment=TextAnchor.MiddleCenter;t.color=Color.white;t.text=value;t.raycastTarget=false;return t;
}
private Button ButtonAt(Transform parent,string caption,Vector2 pos,Vector2 size,UnityEngine.Events.UnityAction action)
{
GameObject go=new GameObject(caption,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);
RectTransform r=go.GetComponent<RectTransform>();r.anchoredPosition=pos;r.sizeDelta=size;go.GetComponent<Image>().color=new Color(.12f,.22f,.3f,.98f);
Button b=go.GetComponent<Button>();b.onClick.AddListener(action);
GameObject lo=new GameObject("Label",typeof(RectTransform),typeof(Text));lo.transform.SetParent(go.transform,false);
RectTransform lr=lo.GetComponent<RectTransform>();lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=new Vector2(5,3);lr.offsetMax=new Vector2(-5,-3);
Text t=lo.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("Arial.ttf");t.fontSize=16;t.alignment=TextAnchor.MiddleCenter;t.color=Color.white;t.text=caption;t.raycastTarget=false;return b;
}
private MobileCombatPanel ResolveLocalPanel(){Unity.Netcode.NetworkManager m=Unity.Netcode.NetworkManager.Singleton;if(m!=null&&m.IsClient&&m.LocalClient!=null&&m.LocalClient.PlayerObject!=null){MobileCombatPanel p=m.LocalClient.PlayerObject.GetComponent<MobileCombatPanel>();if(p!=null&&p!=this)return p;}return this;}
public void EquipSlot(int index){MobileCombatPanel p=ResolveLocalPanel();if(p!=this){p.EquipSlot(index);return;}if(combat!=null&&inventory!=null&&!combat.EquipFromInventory(index))Debug.Log("В слоте нет экипировки.");Refresh();}
public void UseEquipped(){MobileCombatPanel p=ResolveLocalPanel();if(p!=this){p.UseEquipped();return;}if(combat!=null)combat.UseEquipped();Refresh();}
public void Reload(){MobileCombatPanel p=ResolveLocalPanel();if(p!=this){p.Reload();return;}if(combat!=null)combat.ReloadEquipped();Refresh();}
private void Refresh()
{
MobileCombatPanel local=ResolveLocalPanel();if(local!=this){local.Refresh();return;}
if(inventory!=null)for(int i=0;i<quickSlotLabels.Length;i++){if(quickSlotLabels[i]==null)continue;ItemInventory.Slot s=inventory.GetSlot(i);quickSlotLabels[i].text=s==null||s.item==null?"Слот "+(i+1)+"\nПусто":(s.item.CombatItem!=null?s.item.CombatItem.DisplayName:s.item.ItemName)+"\nx"+s.amount;}
if(weaponStatus!=null)weaponStatus.text=combat==null||combat.EquippedItem==null?"ОРУЖИЕ: не выбрано":combat.EquippedItem.DisplayName+" | прочность "+Mathf.CeilToInt(combat.CurrentDurability)+"/"+Mathf.CeilToInt(combat.EquippedItem.Durability);
if(armorStatus!=null)armorStatus.text=armor==null||armor.EquippedArmor==null?"БРОНЯ: не надета":armor.EquippedArmor.DisplayName+" | прочность "+Mathf.CeilToInt(armor.CurrentDurability)+"/"+Mathf.CeilToInt(armor.EquippedArmor.Durability);
if(ammoStatus!=null)ammoStatus.text=combat==null||combat.EquippedItem==null||!combat.EquippedItem.UsesAmmo?"ПАТРОНЫ: -":(combat.IsReloading?"ПЕРЕЗАРЯДКА...":"ПАТРОНЫ: "+combat.CurrentAmmo+"/"+combat.MagazineSize+" | запас "+combat.ReserveAmmo);
}
}