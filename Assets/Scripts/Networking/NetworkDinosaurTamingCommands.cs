using Unity.Netcode;
using UnityEngine;

/// <summary>Серверная проверка кормления динозавров и подводных питомцев.</summary>
[RequireComponent(typeof(NetworkObject))]
public class NetworkDinosaurTamingCommands : NetworkBehaviour
{
    [SerializeField, Min(1f)] private float range = 4f;
    private float nextFeedTime;

    public void RequestFeed(NetworkObject creature)
    {
        if (IsOwner && IsSpawned && creature != null && creature.IsSpawned)
            FeedServerRpc(new NetworkObjectReference(creature));
    }

    [ServerRpc]
    private void FeedServerRpc(NetworkObjectReference reference)
    {
        NetworkPlayerAuthority authority = GetComponent<NetworkPlayerAuthority>();
        if (!IsServer || !IsSpawned || authority == null || authority.Health.Value <= 0f ||
            Time.time < nextFeedTime || !reference.TryGet(out NetworkObject target) ||
            target == null || !target.IsSpawned || Vector3.Distance(transform.position, target.transform.position) > range)
            return;

        Vector3 origin = transform.position + Vector3.up;
        Vector3 delta = target.transform.position - origin;
        if (Physics.Raycast(origin, delta.normalized, out RaycastHit hit, delta.magnitude) &&
            hit.transform.root != target.transform.root) return;

        ItemInventory inventory = GetComponent<ItemInventory>();
        if (inventory == null) return;
        DinosaurTaming dinosaur = target.GetComponentInChildren<DinosaurTaming>(true);
        if (dinosaur != null)
        {
            if (dinosaur.ServerFeed(inventory, transform)) nextFeedTime = Time.time + 0.4f;
            return;
        }

        UnderwaterCreatureTaming underwater = target.GetComponentInChildren<UnderwaterCreatureTaming>(true);
        if (underwater != null && underwater.Feed(inventory, transform))
            nextFeedTime = Time.time + 0.4f;
    }
}
