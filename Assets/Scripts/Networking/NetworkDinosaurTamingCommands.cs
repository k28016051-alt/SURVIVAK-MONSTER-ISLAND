using Unity.Netcode;
using UnityEngine;

/// <summary>Серверная проверка кормления динозавров и подводных питомцев.</summary>
[RequireComponent(typeof(NetworkObject))]
public class NetworkDinosaurTamingCommands : NetworkBehaviour
{
    [SerializeField, Min(1f)] private float range = 4f;
    private float nextFeedTime;

    public void RequestPetCommand(NetworkObject pet, int command)
    {
        if (IsOwner && IsSpawned && pet != null && pet.IsSpawned && command >= 0 && command <= 3)
            PetCommandServerRpc(new NetworkObjectReference(pet), command);
    }

    [ServerRpc]
    private void PetCommandServerRpc(NetworkObjectReference reference, int command)
    {
        NetworkPlayerAuthority authority = GetComponent<NetworkPlayerAuthority>();
        if (!IsServer || !IsSpawned || authority == null || authority.Health.Value <= 0f ||
            command < 0 || command > 3 || Time.time < nextFeedTime ||
            !reference.TryGet(out NetworkObject petObject) || petObject == null || !petObject.IsSpawned ||
            Vector3.Distance(transform.position, petObject.transform.position) > 18f) return;

        DinosaurTaming dinosaur = petObject.GetComponentInChildren<DinosaurTaming>(true);
        PetCompanionController landPet = petObject.GetComponentInChildren<PetCompanionController>(true);
        if (dinosaur != null && landPet != null && dinosaur.IsTamed && landPet.IsOwnedBy(transform))
        {
            landPet.SetCommand((PetCompanionController.Command)command);
            nextFeedTime = Time.time + 0.25f;
            return;
        }

        UnderwaterCreatureTaming underwaterTame = petObject.GetComponentInChildren<UnderwaterCreatureTaming>(true);
        UnderwaterCreatureController underwaterPet = petObject.GetComponentInChildren<UnderwaterCreatureController>(true);
        if (command <= 2 && underwaterTame != null && underwaterPet != null &&
            underwaterTame.IsOwnedBy(transform))
        {
            underwaterPet.SetPetCommand((UnderwaterCreatureController.PetCommand)command);
            nextFeedTime = Time.time + 0.25f;
        }
    }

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
