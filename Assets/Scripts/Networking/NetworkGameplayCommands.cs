using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Server-validated world interactions for networked players.
/// Resource nodes must be NetworkObjects registered in the NetworkManager prefab list.
/// </summary>
[RequireComponent(typeof(NetworkObject))]
public class NetworkGameplayCommands : NetworkBehaviour
{
    [SerializeField, Min(1f)] private float harvestRange = 4f;
    [SerializeField, Min(0.1f)] private float harvestCooldown = 0.45f;
    private float nextHarvestTime;
    private float nextBarrelHitTime;

    public void RequestHarvest(NetworkObject nodeObject)
    {
        if (!IsOwner || !IsSpawned || nodeObject == null || !nodeObject.IsSpawned) return;
        HarvestServerRpc(new NetworkObjectReference(nodeObject));
    }

    public void RequestHitScrapBarrel(NetworkObject barrelObject)
    {
        if (IsOwner && IsSpawned && barrelObject != null && barrelObject.IsSpawned)
            HitScrapBarrelServerRpc(new NetworkObjectReference(barrelObject));
    }

    [ServerRpc]
    private void HarvestServerRpc(NetworkObjectReference nodeReference)
    {
        NetworkPlayerAuthority playerAuthority = GetComponent<NetworkPlayerAuthority>();
        if (!IsServer || playerAuthority == null || playerAuthority.Health.Value <= 0f || Time.time < nextHarvestTime ||
            !nodeReference.TryGet(out NetworkObject nodeObject) || nodeObject == null ||
            !nodeObject.IsSpawned) return;

        ResourceNode node = nodeObject.GetComponent<ResourceNode>();
        Inventory inventory = GetComponent<Inventory>();
        NetworkWeaponAuthority weapon = GetComponent<NetworkWeaponAuthority>();
        if (node == null || inventory == null || weapon == null || !weapon.ServerCanHarvest) return;

        Vector3 origin = transform.position + Vector3.up;
        Vector3 target = node.transform.position;
        Vector3 delta = target - origin;
        float distance = delta.magnitude;
        if (distance > harvestRange || distance < 0.01f) return;

        if (Physics.Raycast(origin, delta.normalized, out RaycastHit hit, distance) &&
            hit.transform.root != nodeObject.transform.root) return;

        nextHarvestTime = Time.time + harvestCooldown;
        int amount = node.Harvest();
        if (amount > 0)
        {
            inventory.Add(node.Type, amount);
            weapon.ServerConsumeDurability(1f);
        }
    }
    [ServerRpc]
    private void HitScrapBarrelServerRpc(NetworkObjectReference barrelReference)
    {
        NetworkPlayerAuthority playerAuthority = GetComponent<NetworkPlayerAuthority>();
        NetworkWeaponAuthority weapon = GetComponent<NetworkWeaponAuthority>();
        Inventory inventory = GetComponent<Inventory>();
        if (!IsServer || playerAuthority == null || playerAuthority.Health.Value <= 0f ||
            weapon == null || inventory == null || Time.time < nextBarrelHitTime ||
            !barrelReference.TryGet(out NetworkObject barrelObject) || barrelObject == null || !barrelObject.IsSpawned)
            return;
        ScrapBarrel barrel = barrelObject.GetComponent<ScrapBarrel>();
        if (barrel == null) return;
        Vector3 origin = transform.position + Vector3.up;
        Vector3 delta = barrel.transform.position - origin;
        float distance = delta.magnitude;
        if (distance > harvestRange || distance < 0.01f) return;
        if (Physics.Raycast(origin, delta.normalized, out RaycastHit hit, distance) &&
            hit.transform.root != barrelObject.transform.root) return;
        if (!weapon.ServerTryGetHitStats(out float damage, out float cooldown)) return;
        nextBarrelHitTime = Time.time + Mathf.Max(0.25f, cooldown);
        barrel.Hit(damage, inventory);
        weapon.ServerConsumeDurability(1f);
    }

}
