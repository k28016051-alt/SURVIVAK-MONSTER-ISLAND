using Unity.Netcode;
using UnityEngine;

/// <summary>Серверные команды взаимодействия с существами: приручение медведя и инкубация яйца.</summary>
[RequireComponent(typeof(NetworkObject))]
public class NetworkCreatureCommands : NetworkBehaviour
{
    [SerializeField, Min(1f)] private float interactionRange = 3.5f;
    private float nextInteractionTime;

    public void RequestFeedBear(NetworkObject bearObject)
    {
        if (IsOwner && IsSpawned && bearObject != null && bearObject.IsSpawned)
            FeedBearServerRpc(new NetworkObjectReference(bearObject));
    }

    public void RequestIncubateGodzillaEgg(NetworkObject eggObject)
    {
        if (IsOwner && IsSpawned && eggObject != null && eggObject.IsSpawned)
            IncubateEggServerRpc(new NetworkObjectReference(eggObject));
    }

    [ServerRpc]
    private void FeedBearServerRpc(NetworkObjectReference bearReference)
    {
        if (!CanInteract() || !bearReference.TryGet(out NetworkObject bearObject) ||
            bearObject == null || !bearObject.IsSpawned) return;
        BearTaming bear = bearObject.GetComponent<BearTaming>();
        ItemInventory inventory = GetComponent<ItemInventory>();
        if (bear == null || inventory == null || !bear.IsKnockedOut || !InRangeAndVisible(bearObject.transform)) return;
        if (bear.FeedFood(inventory, transform)) nextInteractionTime = Time.time + 0.35f;
    }

    [ServerRpc]
    private void IncubateEggServerRpc(NetworkObjectReference eggReference)
    {
        if (!CanInteract() || !eggReference.TryGet(out NetworkObject eggObject) ||
            eggObject == null || !eggObject.IsSpawned || !InRangeAndVisible(eggObject.transform)) return;
        GodzillaEgg egg = eggObject.GetComponent<GodzillaEgg>();
        if (egg != null && egg.BeginIncubation()) nextInteractionTime = Time.time + 1f;
    }

    private bool CanInteract()
    {
        NetworkPlayerAuthority authority = GetComponent<NetworkPlayerAuthority>();
        return IsServer && IsSpawned && authority != null && authority.Health.Value > 0f &&
               Time.time >= nextInteractionTime;
    }

    private bool InRangeAndVisible(Transform target)
    {
        Vector3 origin = transform.position + Vector3.up;
        Vector3 destination = target.position;
        Vector3 delta = destination - origin;
        float distance = delta.magnitude;
        if (distance > interactionRange || distance < 0.01f) return false;
        return !Physics.Raycast(origin, delta.normalized, out RaycastHit hit, distance) ||
               hit.transform.root == target.root;
    }
}
