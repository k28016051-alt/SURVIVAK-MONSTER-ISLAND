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
    [SerializeField] private float c4FuseSeconds = 4f;
    [SerializeField] private LayerMask hitMask = ~0;
    [SerializeField, Min(0f)] private float currentDurability;
    [SerializeField, Min(0)] private int currentAmmo;

    private float nextUseTime;
    private bool reloading;
    private WeaponVisualFeedback visualFeedback;

    public float CurrentDurability => currentDurability;
    public bool HasEquippedItem => equippedItem != null;
    public CombatItemData EquippedItem => equippedItem;
    public int CurrentAmmo => currentAmmo;
    public int MagazineSize => equippedItem != null ? equippedItem.MagazineSize : 0;
    public bool IsReloading => reloading;

    public int ReserveAmmo
    {
        get
        {
            ItemInventory inventory = GetComponent<ItemInventory>();
            return equippedItem != null && equippedItem.AmmoInventoryItem != null && inventory != null
                ? inventory.CountItem(equippedItem.AmmoInventoryItem)
                : 0;
        }
    }

    private void Awake()
    {
        if (aimCamera == null) aimCamera = Camera.main;
        visualFeedback = GetComponent<WeaponVisualFeedback>();
    }

    public void ApplyServerWeaponState(CombatItemData item, int ammo, float durability)
    {
        equippedItem = item;
        currentAmmo = Mathf.Max(0, ammo);
        currentDurability = Mathf.Max(0f, durability);
        reloading = false;
    }

    public bool Equip(CombatItemData item)
    {
        if (item == null || item.IsArmor) return false;

        equippedItem = item;
        currentDurability = item.Durability;
        currentAmmo = item.UsesAmmo ? item.MagazineSize : 0;
        reloading = false;
        return true;
    }

    public bool EquipFromInventory(int slotIndex)
    {
        Unity.Netcode.NetworkObject networkObject = GetComponent<Unity.Netcode.NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned)
        {
            NetworkWeaponAuthority networkWeapon = GetComponent<NetworkWeaponAuthority>();
            if (networkWeapon == null) return false;
            networkWeapon.RequestEquip(slotIndex);
            return true;
        }

        ItemInventory inventory = GetComponent<ItemInventory>();
        if (inventory == null) return false;

        ItemInventory.Slot slot = inventory.GetSlot(slotIndex);
        if (slot == null || slot.item == null || slot.item.CombatItem == null) return false;

        CombatItemData item = slot.item.CombatItem;
        if (item.IsArmor)
        {
            CombatArmor armor = GetComponent<CombatArmor>();
            if (armor == null || !armor.Equip(item)) return false;
        }
        else if (!Equip(item))
        {
            return false;
        }

        return inventory.RemoveFromSlot(slotIndex, 1);
    }

    public void EquipFromInventorySlot0() { EquipFromInventory(0); }
    public void EquipFromInventorySlot1() { EquipFromInventory(1); }
    public void EquipFromInventorySlot2() { EquipFromInventory(2); }
    public void EquipFromInventorySlot3() { EquipFromInventory(3); }

    public void UseEquipped()
    {
        if (equippedItem == null || reloading || Time.time < nextUseTime ||
            currentDurability <= 0f) return;

        Unity.Netcode.NetworkObject networkObject = GetComponent<Unity.Netcode.NetworkObject>();
        bool networked = networkObject != null && networkObject.IsSpawned;
        bool explosiveItem = equippedItem.ItemType == CombatItemType.RPG ||
                             equippedItem.ItemType == CombatItemType.C4;

        if (networked && explosiveItem)
        {
            NetworkWeaponAuthority networkWeapon = GetComponent<NetworkWeaponAuthority>();
            if (networkWeapon != null)
            {
                nextUseTime = Time.time + equippedItem.Cooldown;
                networkWeapon.RequestExplosive();
            }
            return;
        }

        if (aimCamera == null) return;
        if (equippedItem.UsesAmmo && currentAmmo <= 0)
        {
            Debug.Log("Нет патронов. Нажми ПЕРЕЗАРЯДКА.");
            return;
        }

        if (!networked && equippedItem.ItemType == CombatItemType.C4 && c4ChargePrefab == null)
        {
            Debug.LogWarning("SURVIVAK: назначь C4 Charge Prefab в WeaponCombatController.");
            return;
        }

        if (!networked && equippedItem.ItemType == CombatItemType.RPG &&
            (!equippedItem.UsesAmmo || rocketPrefab == null))
        {
            Debug.LogWarning("SURVIVAK: для RPG нужен Rocket Prefab и тип боеприпаса Rocket.");
            return;
        }

        nextUseTime = Time.time + equippedItem.Cooldown;

        if (equippedItem.ItemType == CombatItemType.C4)
        {
            PlaceC4();
            if (visualFeedback != null) visualFeedback.PlayShot();
            SpendDurability();
            return;
        }

        if (equippedItem.ItemType == CombatItemType.RPG)
        {
            Vector3 direction = aimCamera.transform.forward;
            Vector3 spawn = muzzle != null
                ? muzzle.position
                : aimCamera.transform.position + direction * .8f;

            GameObject rocket = Instantiate(rocketPrefab, spawn, Quaternion.LookRotation(direction));
            RocketProjectile projectile = rocket.GetComponent<RocketProjectile>();
            if (projectile == null) projectile = rocket.AddComponent<RocketProjectile>();
            projectile.Launch(equippedItem, gameObject, direction);

            if (visualFeedback != null) visualFeedback.PlayShot();
            currentAmmo--;
            SpendDurability();
            return;
        }

        Ray ray = new Ray(aimCamera.transform.position, aimCamera.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, equippedItem.Range, hitMask)) return;

        if (equippedItem.ItemType == CombatItemType.Hatchet ||
            equippedItem.ItemType == CombatItemType.Pickaxe)
        {
            ResourceNode node = hit.collider.GetComponentInParent<ResourceNode>();
            Inventory resourceInventory = GetComponent<Inventory>();
            if (node != null && resourceInventory != null)
            {
                if (networked)
                {
                    Unity.Netcode.NetworkObject nodeNetworkObject = node.GetComponent<Unity.Netcode.NetworkObject>();
                    NetworkGameplayCommands commands = GetComponent<NetworkGameplayCommands>();
                    if (nodeNetworkObject != null && nodeNetworkObject.IsSpawned && commands != null)
                        commands.RequestHarvest(nodeNetworkObject);
                    return;
                }

                int amount = node.Harvest();
                if (amount > 0)
                {
                    resourceInventory.Add(node.Type, amount);
                    SpendDurability();
                }
                return;
            }
        }

        if (networked)
        {
            Unity.Netcode.NetworkObject targetNetworkObject = hit.collider.GetComponentInParent<Unity.Netcode.NetworkObject>();
            NetworkWeaponAuthority networkWeapon = GetComponent<NetworkWeaponAuthority>();
            if (targetNetworkObject != null && targetNetworkObject.IsSpawned && networkWeapon != null)
                networkWeapon.RequestAttack(targetNetworkObject);
            // Never apply client-side damage, ammo consumption or durability in a network session.
            return;
        }

        ApplyHit(hit.collider, equippedItem.Damage);
        if (visualFeedback != null)
        {
            visualFeedback.PlayShot();
            visualFeedback.PlayImpact(hit.point);
        }

        if (equippedItem.UsesAmmo) currentAmmo--;
        SpendDurability();
    }

    // Вызывается только сервером после серверной проверки запроса на перезарядку.
    public bool StartServerReload()
    {
        Unity.Netcode.NetworkObject networkObject = GetComponent<Unity.Netcode.NetworkObject>();
        if (networkObject == null || !networkObject.IsSpawned || networkObject.NetworkManager == null ||
            !networkObject.NetworkManager.IsServer || equippedItem == null || !equippedItem.UsesAmmo ||
            reloading || currentAmmo >= equippedItem.MagazineSize || equippedItem.AmmoInventoryItem == null)
            return false;
        ItemInventory serverInventory = GetComponent<ItemInventory>();
        if (serverInventory == null || !serverInventory.HasItem(equippedItem.AmmoInventoryItem, 1)) return false;
        StartCoroutine(ReloadRoutine(equippedItem));
        return true;
    }

    public void ReloadEquipped()
    {
        Unity.Netcode.NetworkObject networkObject = GetComponent<Unity.Netcode.NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned)
        {
            NetworkWeaponAuthority networkWeapon = GetComponent<NetworkWeaponAuthority>();
            if (networkWeapon != null) networkWeapon.RequestReload();
            return;
        }

        if (equippedItem == null || !equippedItem.UsesAmmo || reloading ||
            currentAmmo >= equippedItem.MagazineSize) return;

        ItemInventory inventory = GetComponent<ItemInventory>();
        if (inventory == null || equippedItem.AmmoInventoryItem == null ||
            !inventory.HasItem(equippedItem.AmmoInventoryItem, 1)) return;

        if (visualFeedback != null) visualFeedback.PlayReload();
        StartCoroutine(ReloadRoutine(equippedItem));
    }

    private IEnumerator ReloadRoutine(CombatItemData reloadItem)
    {
        reloading = true;
        yield return new WaitForSeconds(reloadItem.ReloadTime);

        // Если за время перезарядки оружие сменили, старый магазин не трогаем.
        if (equippedItem == reloadItem && reloadItem.AmmoInventoryItem != null)
        {
            ItemInventory inventory = GetComponent<ItemInventory>();
            int needed = reloadItem.MagazineSize - currentAmmo;
            int available = inventory != null
                ? inventory.CountItem(reloadItem.AmmoInventoryItem)
                : 0;
            int load = Mathf.Min(needed, available);

            if (load > 0 && inventory.RemoveItem(reloadItem.AmmoInventoryItem, load))
                currentAmmo += load;
        }

        reloading = false;
    }

    private void SpendDurability()
    {
        currentDurability = Mathf.Max(0f, currentDurability - 1f);
    }

    private void ApplyHit(Collider hit, float damage)
    {
        Unity.Netcode.NetworkObject attackerObject = GetComponent<Unity.Netcode.NetworkObject>();
        if (attackerObject != null && attackerObject.IsSpawned)
        {
            Unity.Netcode.NetworkObject targetObject = hit.GetComponentInParent<Unity.Netcode.NetworkObject>();
            NetworkWeaponAuthority authority = GetComponent<NetworkWeaponAuthority>();
            if (authority != null && targetObject != null && targetObject.IsSpawned)
                authority.RequestAttack(targetObject);
            // Не выполняем локальный урон на клиенте: попадание без серверного NetworkObject не считается.
            return;
        }
        if (equippedItem != null && equippedItem.ItemType == CombatItemType.WoodenClub)
        {
            BearTaming bear = hit.GetComponentInParent<BearTaming>();
            if (bear != null) { bear.ApplyClubHit(damage); return; }
        }

        CreatureAI creature = hit.GetComponentInParent<CreatureAI>();
        if (creature != null) { creature.TakeDamage(damage); return; }

        PvPPlayerIdentity targetPlayer = hit.GetComponentInParent<PvPPlayerIdentity>();
        if (targetPlayer != null)
        {
            PvPPlayerIdentity attacker = GetComponent<PvPPlayerIdentity>();
            if (attacker == null || !attacker.CanDamage(targetPlayer)) return;
            Health playerHealth = targetPlayer.GetComponent<Health>();
            if (playerHealth != null) playerHealth.TakeDamage(damage, gameObject);
            return;
        }

        Health health = hit.GetComponentInParent<Health>();
        if (health != null) { health.TakeDamage(damage); return; }

        CombatStructureHealth structure = hit.GetComponentInParent<CombatStructureHealth>();
        if (structure != null) structure.TakeDamage(damage, equippedItem);
    }

    private void PlaceC4()
    {
        Ray ray = new Ray(aimCamera.transform.position, aimCamera.transform.forward);
        Vector3 position = aimCamera.transform.position + aimCamera.transform.forward * 2f;
        if (Physics.Raycast(ray, out RaycastHit hit, equippedItem.Range, hitMask))
            position = hit.point;

        GameObject charge = Instantiate(c4ChargePrefab, position, Quaternion.identity);
        TimedCombatExplosive explosive = charge.GetComponent<TimedCombatExplosive>();
        if (explosive == null) explosive = charge.AddComponent<TimedCombatExplosive>();
        explosive.Initialize(equippedItem, c4FuseSeconds, gameObject);
    }
}