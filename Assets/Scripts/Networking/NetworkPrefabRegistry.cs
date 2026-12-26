using Unity.Netcode;
using UnityEngine;

/// <summary>Registers generated gameplay prefabs before the user starts a network session.</summary>
[RequireComponent(typeof(NetworkManager))]
public class NetworkPrefabRegistry : MonoBehaviour
{
    [SerializeField] private GameObject[] prefabs;
    private bool registered;

    private void Start()
    {
        RegisterPrefabs();
    }

    public void RegisterPrefabs()
    {
        if (registered) return;
        NetworkManager manager = GetComponent<NetworkManager>();
        if (manager == null || manager.IsListening) return;
        if (prefabs != null)
            foreach (GameObject prefab in prefabs)
                if (prefab != null && prefab.GetComponent<NetworkObject>() != null)
                    manager.AddNetworkPrefab(prefab);
        registered = true;
    }
}
