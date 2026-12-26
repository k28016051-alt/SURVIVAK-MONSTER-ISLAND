using UnityEngine;
public enum SurvivalItemType { None, Food, Water }
public enum DinosaurEquipmentItemType { None, Saddle, Armor }
public enum InventoryAmmoType { None, Pistol, Rifle, ShotgunShell, Rocket }
[CreateAssetMenu(fileName="NewItem",menuName="SURVIVAK/Предмет")]
public class InventoryItemData : ScriptableObject
{
[SerializeField] private string itemName="Новый предмет";
[TextArea][SerializeField] private string description;
[SerializeField] private Sprite icon;
[Min(1)][SerializeField] private int maxStack=20;
[SerializeField] private bool loseOnDeath=false;
[Header("Подводное снаряжение")]
[SerializeField] private bool scubaTank=false;
[Header("Использование")]
[SerializeField] private SurvivalItemType survivalType=SurvivalItemType.None;
[SerializeField,Min(0)] private float restoreAmount;
[Header("Экипировка игрока")]
[SerializeField] private CombatItemData combatItem;
[Header("Боеприпасы")]
[SerializeField] private InventoryAmmoType ammoType=InventoryAmmoType.None;
[Header("Экипировка динозавра")]
[SerializeField] private DinosaurEquipmentItemType dinosaurEquipmentType;
[SerializeField,Range(0f,.8f)] private float armorDamageReduction=.15f;
[SerializeField,Min(1f)] private float armorDurability=100f;
public string ItemName=>itemName;
public string Description=>description;
public Sprite Icon=>icon;
public int MaxStack=>Mathf.Max(1,maxStack);
public bool LoseOnDeath=>loseOnDeath;
public bool IsScubaTank=>scubaTank;
public SurvivalItemType SurvivalType=>survivalType;
public float RestoreAmount=>Mathf.Max(0,restoreAmount);
public bool IsConsumable=>survivalType!=SurvivalItemType.None && restoreAmount>0;
public CombatItemData CombatItem=>combatItem;
public InventoryAmmoType AmmoType=>ammoType;
public bool IsAmmo=>ammoType!=InventoryAmmoType.None;
public DinosaurEquipmentItemType DinosaurEquipmentType=>dinosaurEquipmentType;
public float ArmorDamageReduction=>Mathf.Clamp(armorDamageReduction,0f,.8f);
public float ArmorDurability=>Mathf.Max(1f,armorDurability);
}