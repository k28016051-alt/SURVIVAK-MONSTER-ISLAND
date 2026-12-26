using System.Collections;
using Unity.Netcode;
using Unity.Collections;
using UnityEngine;

/// <summary>Server-owned equip/reload/weapon damage validation. Add to the player NetworkObject prefab.</summary>
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(ItemInventory))]
[RequireComponent(typeof(WeaponCombatController))]
public class NetworkWeaponAuthority : NetworkBehaviour
{
    private WeaponCombatController weapon;
    private ItemInventory inventory;
    private float nextAttack;
    private float nextEquipTime;
    private float nextReloadTime;
    [SerializeField] private CombatItemData[] weaponCatalog;
    [SerializeField] private GameObject networkRocketPrefab;
    [SerializeField] private GameObject networkC4Prefab;
    [SerializeField, Min(0.1f)] private float c4FuseSeconds = 4f;
    private NetworkVariable<FixedString64Bytes> equippedAssetName = new NetworkVariable<FixedString64Bytes>(
        default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private NetworkVariable<int> serverAmmo = new NetworkVariable<int>(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private NetworkVariable<float> serverDurability = new NetworkVariable<float>(0f,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private NetworkVariable<FixedString64Bytes> equippedArmorAssetName = new NetworkVariable<FixedString64Bytes>(
        default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private NetworkVariable<float> serverArmorDurability = new NetworkVariable<float>(0f,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private float nextArmorSync;

    private void Awake()
    {
        weapon = GetComponent<WeaponCombatController>();
        inventory = GetComponent<ItemInventory>();
    }

    public override void OnNetworkSpawn()
    {
        equippedAssetName.OnValueChanged += OnWeaponStateChanged;
        serverAmmo.OnValueChanged += OnAmmoChanged;
        serverDurability.OnValueChanged += OnDurabilityChanged;
        equippedArmorAssetName.OnValueChanged += OnArmorStateChanged;
        serverArmorDurability.OnValueChanged += OnArmorDurabilityChanged;
        ApplyWeaponState();
        ApplyArmorState();
    }

    public override void OnNetworkDespawn()
    {
        equippedAssetName.OnValueChanged -= OnWeaponStateChanged;
        serverAmmo.OnValueChanged -= OnAmmoChanged;
        serverDurability.OnValueChanged -= OnDurabilityChanged;
        equippedArmorAssetName.OnValueChanged -= OnArmorStateChanged;
        serverArmorDurability.OnValueChanged -= OnArmorDurabilityChanged;
    }

    private void OnWeaponStateChanged(FixedString64Bytes previous, FixedString64Bytes current) => ApplyWeaponState();
    private void OnAmmoChanged(int previous, int current) => ApplyWeaponState();
    private void OnDurabilityChanged(float previous, float current) => ApplyWeaponState();
    private void OnArmorStateChanged(FixedString64Bytes previous, FixedString64Bytes current) => ApplyArmorState();
    private void OnArmorDurabilityChanged(float previous, float current) => ApplyArmorState();

    private void ApplyWeaponState()
    {
        if (IsServer || weapon == null) return;
        string assetName = equippedAssetName.Value.ToString();
        CombatItemData found = null;
        if (!string.IsNullOrEmpty(assetName) && weaponCatalog != null)
            foreach (CombatItemData candidate in weaponCatalog)
                if (candidate != null && candidate.name == assetName) { found = candidate; break; }
        weapon.ApplyServerWeaponState(found, serverAmmo.Value, serverDurability.Value);
    }

    private void ApplyArmorState()
    {
        if (IsServer) return;
        CombatArmor armor = GetComponent<CombatArmor>();
        if (armor == null) return;
        string assetName = equippedArmorAssetName.Value.ToString();
        CombatItemData found = null;
        if (!string.IsNullOrEmpty(assetName) && weaponCatalog != null)
            foreach (CombatItemData candidate in weaponCatalog)
                if (candidate != null && candidate.name == assetName) { found = candidate; break; }
        armor.ApplyServerArmorState(found, serverArmorDurability.Value);
    }

    private void Update()
    {
        if (!IsServer || !IsSpawned || Time.unscaledTime < nextArmorSync) return;
        nextArmorSync = Time.unscaledTime + 0.2f;
        CombatArmor armor = GetComponent<CombatArmor>();
        if (armor == null) return;
        string name = armor.EquippedArmor != null ? armor.EquippedArmor.name : string.Empty;
        equippedArmorAssetName.Value = string.IsNullOrEmpty(name) ? default : new FixedString64Bytes(name);
        serverArmorDurability.Value = armor.CurrentDurability;
    }

    public void RequestEquip(int slot)
    {
        if (IsOwner && IsSpawned) EquipServerRpc(slot);
    }

    public void RequestReload()
    {
        if (IsOwner && IsSpawned) ReloadServerRpc();
    }

    public void RequestAttack(NetworkObject target)
    {
        if (IsOwner && IsSpawned && target != null && target.IsSpawned)
            AttackServerRpc(new NetworkObjectReference(target));
    }

    public void RequestExplosive()
    {
        if (IsOwner && IsSpawned) ExplosiveServerRpc();
    }

    public bool ServerTryGetHitStats(out float damage, out float cooldown)
    {
        damage = 10f;
        cooldown = 0.6f;
        if (!IsServer || weapon == null || weapon.EquippedItem == null ||
            weapon.EquippedItem.IsArmor || weapon.CurrentDurability <= 0f) return false;
        damage = weapon.EquippedItem.Damage;
        cooldown = weapon.EquippedItem.Cooldown;
        return damage > 0f;
    }

    public bool ServerCanHarvest
    {
        get
        {
            if (!IsServer || weapon == null || weapon.EquippedItem == null ||
                weapon.CurrentDurability <= 0f) return false;
            return weapon.EquippedItem.ItemType == CombatItemType.Hatchet ||
                   weapon.EquippedItem.ItemType == CombatItemType.Pickaxe;
        }
    }

    public void ServerConsumeDurability(float amount)
    {
        if (!IsServer || weapon == null || weapon.EquippedItem == null || amount <= 0f) return;
        serverDurability.Value = Mathf.Max(0f, serverDurability.Value - amount);
        weapon.ApplyServerWeaponState(weapon.EquippedItem, serverAmmo.Value, serverDurability.Value);
    }

    [ServerRpc]
    private void ExplosiveServerRpc()
    {
        NetworkPlayerAuthority playerAuthority = GetComponent<NetworkPlayerAuthority>();
        if (!IsServer || playerAuthority == null || playerAuthority.Health.Value <= 0f ||
            weapon == null || weapon.EquippedItem == null || weapon.IsReloading || Time.time < nextAttack || weapon.CurrentDurability <= 0f) return;
        CombatItemData item = weapon.EquippedItem;
        if (item.ItemType != CombatItemType.RPG && item.ItemType != CombatItemType.C4) return;

        if (item.ItemType == CombatItemType.RPG)
        {
            if (networkRocketPrefab == null || !item.UsesAmmo || serverAmmo.Value <= 0) return;
            NetworkObject rocketObject = networkRocketPrefab.GetComponent<NetworkObject>();
            if (rocketObject == null) return;
            Vector3 direction = transform.forward;
            Vector3 spawn = transform.position + Vector3.up * 1.2f + direction * 1.0f;
            GameObject rocket = Instantiate(networkRocketPrefab, spawn, Quaternion.LookRotation(direction));
            NetworkObject spawnedRocket = rocket.GetComponent<NetworkObject>();
            spawnedRocket.Spawn(true);
            RocketProjectile projectile = rocket.GetComponent<RocketProjectile>();
            if (projectile == null) { spawnedRocket.Despawn(true); return; }
            projectile.Launch(item, gameObject, direction);
            serverAmmo.Value--;
        }
        else
        {
            // C4 is a consumable charge: the server requires and spends one loaded charge.
            if (!item.UsesAmmo || serverAmmo.Value <= 0 || networkC4Prefab == null) return;
            NetworkObject chargePrefabObject = networkC4Prefab.GetComponent<NetworkObject>();
            if (chargePrefabObject == null) return;
            Vector3 position = transform.position + Vector3.up * 0.5f + transform.forward * 1.2f;
            GameObject charge = Instantiate(networkC4Prefab, position, Quaternion.identity);
            NetworkObject spawnedCharge = charge.GetComponent<NetworkObject>();
            spawnedCharge.Spawn(true);
            TimedCombatExplosive explosive = charge.GetComponent<TimedCombatExplosive>();
            if (explosive == null) { spawnedCharge.Despawn(true); return; }
            explosive.Initialize(item, c4FuseSeconds, gameObject);
            serverAmmo.Value--;
        }

        nextAttack = Time.time + item.Cooldown;
        serverDurability.Value = Mathf.Max(0f, serverDurability.Value - 1f);
        weapon.ApplyServerWeaponState(item, serverAmmo.Value, serverDurability.Value);
    }

    [ServerRpc]
    private void EquipServerRpc(int slot)
    {
        NetworkPlayerAuthority authority = GetComponent<NetworkPlayerAuthority>();
        if (!IsServer || authority == null || authority.Health.Value <= 0f || Time.time < nextEquipTime ||
            inventory == null || weapon == null || weapon.IsReloading || slot < 0 || slot >= inventory.SlotCount) return;
        nextEquipTime = Time.time + 0.15f;
        ItemInventory.Slot entry = inventory.GetSlot(slot);
        NetworkPlayerAuthority authority = GetComponent<NetworkPlayerAuthority>();
        if (!IsServer || authority == null || authority.Health.Value <= 0f || entry == null ||
            entry.item == null || entry.item.CombatItem == null || entry.amount < 1) return;
        CombatItemData selectedWeapon = entry.item.CombatItem;
        if (selectedWeapon.IsArmor)
        {
            CombatArmor armor = GetComponent<CombatArmor>();
            if (armor == null || !armor.Equip(selectedWeapon) || !inventory.RemoveFromSlot(slot, 1)) return;
            equippedArmorAssetName.Value = new FixedString64Bytes(selectedWeapon.name);
            serverArmorDurability.Value = armor.CurrentDurability;
            return;
        }
        if (!weapon.Equip(selectedWeapon) || !inventory.RemoveFromSlot(slot, 1)) return;
        equippedAssetName.Value = new FixedString64Bytes(selectedWeapon.name);
        serverAmmo.Value = weapon.CurrentAmmo;
        serverDurability.Value = weapon.CurrentDurability;
        ApplyWeaponState();
    }

    [ServerRpc]
    private void ReloadServerRpc()
    {
        NetworkPlayerAuthority authority = GetComponent<NetworkPlayerAuthority>();
        if (!IsServer || authority == null || authority.Health.Value <= 0f || Time.time < nextReloadTime ||
            weapon == null || inventory == null || weapon.EquippedItem == null ||
            !weapon.EquippedItem.UsesAmmo || weapon.CurrentAmmo >= weapon.MagazineSize) return;
        nextReloadTime = Time.time + 0.35f;
        if (!weapon.StartServerReload()) return;
        StartCoroutine(PublishReloadAfterDelay(weapon.EquippedItem.ReloadTime));
    }

    private IEnumerator PublishReloadAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay + 0.1f);
        if (weapon != null)
        {
            serverAmmo.Value = weapon.CurrentAmmo;
            serverDurability.Value = weapon.CurrentDurability;
            ApplyWeaponState();
        }
    }

    [ServerRpc]
    private void AttackServerRpc(NetworkObjectReference targetReference)
    {
        NetworkPlayerAuthority playerAuthority = GetComponent<NetworkPlayerAuthority>();
        if (!IsServer || playerAuthority == null || playerAuthority.Health.Value <= 0f ||
            weapon == null || weapon.EquippedItem == null || weapon.IsReloading || Time.time < nextAttack || weapon.CurrentDurability <= 0f) return;
        if (!targetReference.TryGet(out NetworkObject target) || target == null || !target.IsSpawned) return;
        CombatItemData item = weapon.EquippedItem;
        if (item.ItemType == CombatItemType.RPG || item.ItemType == CombatItemType.C4) return;
        if (Vector3.Distance(transform.position, target.transform.position) > item.Range) return;

        Vector3 origin = transform.position + Vector3.up;
        Vector3 delta = target.transform.position + Vector3.up - origin;
        float distance = delta.magnitude;
        if (distance > 0.01f && Physics.Raycast(origin, delta.normalized, out RaycastHit hit, distance) &&
            hit.transform.root != target.transform.root) return;

        PvPPlayerIdentity attacker = GetComponent<PvPPlayerIdentity>();
        PvPPlayerIdentity victim = target.GetComponent<PvPPlayerIdentity>();
        if (victim != null && (attacker == null || !attacker.CanDamage(victim))) return;

        if (item.UsesAmmo)
        {
            if (serverAmmo.Value <= 0) return;
            serverAmmo.Value--;
        }

        nextAttack = Time.time + item.Cooldown;
        float damage = item.Damage;
        BearTaming bear = target.GetComponent<BearTaming>();
        if (bear != null && item.ItemType == CombatItemType.WoodenClub)
        {
            bear.ApplyClubHit(damage);
        }
        else
        {
        CreatureAI creature = target.GetComponent<CreatureAI>();
        if (creature != null) creature.TakeDamage(damage);
        else
        {
            Health health = target.GetComponent<Health>();
            if (health != null)
            {
                health.TakeDamage(damage, gameObject);
                NetworkPlayerAuthority targetAuthority = target.GetComponent<NetworkPlayerAuthority>();
                if (targetAuthority != null)
                    targetAuthority.ServerSetHealth(health.CurrentHealth);
            }
            else
            {
                CombatStructureHealth structure = target.GetComponent<CombatStructureHealth>();
                if (structure != null) structure.TakeDamage(damage, item);
            }
        }
        }
        serverDurability.Value = Mathf.Max(0f, serverDurability.Value - 1f);
        weapon.ApplyServerWeaponState(item, serverAmmo.Value, serverDurability.Value);
    }
}
