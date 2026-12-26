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
    [SerializeField] private CombatItemData[] weaponCatalog;
    private NetworkVariable<FixedString64Bytes> equippedAssetName = new NetworkVariable<FixedString64Bytes>(
        default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private NetworkVariable<int> serverAmmo = new NetworkVariable<int>(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private NetworkVariable<float> serverDurability = new NetworkVariable<float>(0f,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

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
        ApplyWeaponState();
    }

    public override void OnNetworkDespawn()
    {
        equippedAssetName.OnValueChanged -= OnWeaponStateChanged;
        serverAmmo.OnValueChanged -= OnAmmoChanged;
        serverDurability.OnValueChanged -= OnDurabilityChanged;
    }

    private void OnWeaponStateChanged(FixedString64Bytes previous, FixedString64Bytes current) => ApplyWeaponState();
    private void OnAmmoChanged(int previous, int current) => ApplyWeaponState();
    private void OnDurabilityChanged(float previous, float current) => ApplyWeaponState();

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

    [ServerRpc]
    private void EquipServerRpc(int slot)
    {
        if (inventory == null || weapon == null || slot < 0 || slot >= inventory.SlotCount) return;
        ItemInventory.Slot entry = inventory.GetSlot(slot);
        if (entry == null || entry.item == null || entry.item.CombatItem == null ||
            entry.item.CombatItem.IsArmor || entry.amount < 1) return;
        if (!weapon.Equip(entry.item.CombatItem)) return;
        if (!inventory.RemoveFromSlot(slot, 1)) return;
        equippedAssetName.Value = new FixedString64Bytes(entry.item.CombatItem.name);
        serverAmmo.Value = weapon.CurrentAmmo;
        serverDurability.Value = weapon.CurrentDurability;
        ApplyWeaponState();
    }

    [ServerRpc]
    private void ReloadServerRpc()
    {
        if (weapon == null || inventory == null || weapon.EquippedItem == null ||
            !weapon.EquippedItem.UsesAmmo || weapon.CurrentAmmo >= weapon.MagazineSize) return;
        weapon.ReloadEquipped();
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
        if (!IsServer || weapon == null || weapon.EquippedItem == null ||
            Time.time < nextAttack || weapon.CurrentDurability <= 0f) return;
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
        CreatureAI creature = target.GetComponent<CreatureAI>();
        if (creature != null) creature.TakeDamage(damage);
        else
        {
            Health health = target.GetComponent<Health>();
            if (health != null) health.TakeDamage(damage, gameObject);
            else
            {
                CombatStructureHealth structure = target.GetComponent<CombatStructureHealth>();
                if (structure != null) structure.TakeDamage(damage, item);
            }
        }
        serverDurability.Value = Mathf.Max(0f, serverDurability.Value - 1f);
        weapon.ApplyServerWeaponState(item, serverAmmo.Value, serverDurability.Value);
    }
}
