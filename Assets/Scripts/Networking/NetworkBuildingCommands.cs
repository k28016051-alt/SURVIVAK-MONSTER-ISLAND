using Unity.Netcode;
using UnityEngine;

/// <summary>Серверные запросы к сундукам, шкафам территории и дверным замкам.</summary>
[RequireComponent(typeof(NetworkObject))]
public class NetworkBuildingCommands : NetworkBehaviour
{
    [SerializeField, Min(1f)] private float range = 4f;
    [SerializeField, Min(0.1f)] private float actionCooldown = 0.25f;
    private float nextAction;

    public void RequestChestTransfer(NetworkObject chest, int resourceType, int amount, bool deposit)
    {
        if (IsOwner && IsSpawned && chest != null && chest.IsSpawned && amount > 0)
            ChestTransferServerRpc(new NetworkObjectReference(chest), resourceType, amount, deposit);
    }

    public void RequestCupboardTransfer(NetworkObject cupboard, int resourceType, int amount, bool deposit)
    {
        if (IsOwner && IsSpawned && cupboard != null && cupboard.IsSpawned && amount > 0)
            CupboardTransferServerRpc(new NetworkObjectReference(cupboard), resourceType, amount, deposit);
    }

    public void RequestDoorUnlock(NetworkObject door, string code)
    {
        if (IsOwner && IsSpawned && door != null && door.IsSpawned)
            DoorUnlockServerRpc(new NetworkObjectReference(door), code ?? string.Empty);
    }

    private bool CanAct(Transform target)
    {
        NetworkPlayerAuthority authority = GetComponent<NetworkPlayerAuthority>();
        if (!IsServer || !IsSpawned || authority == null || authority.Health.Value <= 0f ||
            target == null || Time.time < nextAction || Vector3.Distance(transform.position, target.position) > range)
            return false;
        nextAction = Time.time + actionCooldown;
        return true;
    }

    [ServerRpc]
    private void ChestTransferServerRpc(NetworkObjectReference reference, int typeValue, int amount, bool deposit)
    {
        if (typeValue < 0 || typeValue > 4 || amount < 1 || amount > 10000 ||
            !reference.TryGet(out NetworkObject target) || target == null || !target.IsSpawned ||
            !CanAct(target.transform)) return;
        StorageChest chest = target.GetComponentInChildren<StorageChest>(true);
        Inventory inventory = GetComponent<Inventory>();
        NetworkResourceInventorySync sync = GetComponent<NetworkResourceInventorySync>();
        PvPPlayerIdentity identity = GetComponent<PvPPlayerIdentity>();
        if (chest == null || inventory == null || identity == null) return;

        // Сундуки внутри защищённой территории доступны только владельцу и его авторизованным игрокам.
        TerritoryCupboard[] cupboards = FindObjectsByType<TerritoryCupboard>(FindObjectsSortMode.None);
        foreach (TerritoryCupboard cupboard in cupboards)
        {
            if (cupboard != null &&
                Vector3.Distance(cupboard.transform.position, target.transform.position) <= cupboard.ProtectionRadius &&
                !cupboard.CanAccess(identity.PlayerId)) return;
        }

        ResourceNode.ResourceType type = (ResourceNode.ResourceType)typeValue;
        int moved = deposit ? chest.Deposit(inventory, type, amount) : chest.Withdraw(inventory, type, amount);
        if (moved > 0 && sync != null) sync.ServerPublishNow();
    }

    [ServerRpc]
    private void CupboardTransferServerRpc(NetworkObjectReference reference, int typeValue, int amount, bool deposit)
    {
        if (typeValue < 0 || typeValue > 2 || amount < 1 || amount > 10000 ||
            !reference.TryGet(out NetworkObject target) || target == null || !target.IsSpawned ||
            !CanAct(target.transform)) return;
        TerritoryCupboard cupboard = target.GetComponentInChildren<TerritoryCupboard>(true);
        PvPPlayerIdentity identity = GetComponent<PvPPlayerIdentity>();
        Inventory inventory = GetComponent<Inventory>();
        if (cupboard == null || identity == null || inventory == null || !cupboard.CanAccess(identity.PlayerId)) return;
        int moved = 0;
        if (typeValue == 0) moved = deposit ? cupboard.DepositWood(inventory, amount) : cupboard.WithdrawWood(inventory, amount);
        if (typeValue == 1) moved = deposit ? cupboard.DepositStone(inventory, amount) : cupboard.WithdrawStone(inventory, amount);
        if (typeValue == 2) moved = deposit ? cupboard.DepositMetal(inventory, amount) : cupboard.WithdrawMetal(inventory, amount);
        if (moved > 0 && GetComponent<NetworkResourceInventorySync>() is NetworkResourceInventorySync sync)
            sync.ServerPublishNow();
    }

    [ServerRpc]
    private void DoorUnlockServerRpc(NetworkObjectReference reference, string code)
    {
        if (code == null || code.Length != 4 || !reference.TryGet(out NetworkObject target) ||
            target == null || !target.IsSpawned || !CanAct(target.transform)) return;
        DoorLock door = target.GetComponentInChildren<DoorLock>(true);
        if (door == null) return;
        TerritoryCupboard[] cupboards = FindObjectsByType<TerritoryCupboard>(FindObjectsSortMode.None);
        PvPPlayerIdentity identity = GetComponent<PvPPlayerIdentity>();
        string playerId = identity != null ? identity.PlayerId : string.Empty;
        foreach (TerritoryCupboard cupboard in cupboards)
        {
            if (cupboard != null && Vector3.Distance(cupboard.transform.position, target.transform.position) <= cupboard.ProtectionRadius &&
                !cupboard.CanAccess(playerId)) return;
        }
        door.TryUnlock(code);
    }
}
