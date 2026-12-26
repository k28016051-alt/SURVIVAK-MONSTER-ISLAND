using Unity.Netcode;
using UnityEngine;

public class ResourceNode : NetworkBehaviour
{
    public enum ResourceType
    {
        Wood,
        Stone,
        Fiber,
        Metal,
        HighQualityMetal,
        Scrap
    }

    [SerializeField] private ResourceType resourceType = ResourceType.Wood;
    [SerializeField] private int amountRemaining = 10;
    [SerializeField] private int amountPerHit = 1;
    private NetworkVariable<int> replicatedRemaining = new NetworkVariable<int>(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public ResourceType Type => resourceType;
    public int AmountRemaining => IsSpawned ? replicatedRemaining.Value : amountRemaining;

    public override void OnNetworkSpawn()
    {
        replicatedRemaining.OnValueChanged += OnRemainingChanged;
        if (IsServer) replicatedRemaining.Value = Mathf.Max(0, amountRemaining);
        else amountRemaining = replicatedRemaining.Value;
    }

    public override void OnNetworkDespawn()
    {
        replicatedRemaining.OnValueChanged -= OnRemainingChanged;
    }

    private void OnRemainingChanged(int previous, int current)
    {
        amountRemaining = current;
    }

    public int Harvest()
    {
        if (IsSpawned && !IsServer) return 0;
        if (amountRemaining <= 0) return 0;
        int gathered = Mathf.Min(amountPerHit, amountRemaining);
        amountRemaining -= gathered;
        if (IsSpawned) replicatedRemaining.Value = amountRemaining;
        if (amountRemaining <= 0)
        {
            NetworkObject networkObject = GetComponent<NetworkObject>();
            if (networkObject != null && networkObject.IsSpawned && networkObject.IsServer)
                networkObject.Despawn(true);
            else gameObject.SetActive(false);
        }
        return gathered;
    }
}