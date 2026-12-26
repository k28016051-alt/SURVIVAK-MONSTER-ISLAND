using Unity.Netcode;
using UnityEngine;

/// <summary>Периодически реплицирует старые ресурсные счётчики Inventory с сервера на клиентов.</summary>
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(Inventory))]
public class NetworkResourceInventorySync : NetworkBehaviour
{
    private NetworkVariable<int> wood = new NetworkVariable<int>(0);
    private NetworkVariable<int> stone = new NetworkVariable<int>(0);
    private NetworkVariable<int> fiber = new NetworkVariable<int>(0);
    private NetworkVariable<int> metal = new NetworkVariable<int>(0);
    private NetworkVariable<int> highQualityMetal = new NetworkVariable<int>(0);
    private NetworkVariable<int> scrap = new NetworkVariable<int>(0);
    [SerializeField, Min(0.1f)] private float syncInterval = 0.2f;
    private Inventory inventory;
    private float nextSync;

    private void Awake() { inventory = GetComponent<Inventory>(); }

    public override void OnNetworkSpawn()
    {
        wood.OnValueChanged += OnAnyChanged;
        stone.OnValueChanged += OnAnyChanged;
        fiber.OnValueChanged += OnAnyChanged;
        metal.OnValueChanged += OnAnyChanged;
        highQualityMetal.OnValueChanged += OnAnyChanged;
        scrap.OnValueChanged += OnAnyChanged;
        if (IsServer) Publish();
        else Apply();
    }

    public override void OnNetworkDespawn()
    {
        wood.OnValueChanged -= OnAnyChanged;
        stone.OnValueChanged -= OnAnyChanged;
        fiber.OnValueChanged -= OnAnyChanged;
        metal.OnValueChanged -= OnAnyChanged;
        highQualityMetal.OnValueChanged -= OnAnyChanged;
        scrap.OnValueChanged -= OnAnyChanged;
    }

    private void Update()
    {
        if (!IsServer || !IsSpawned || Time.unscaledTime < nextSync) return;
        nextSync = Time.unscaledTime + Mathf.Max(0.1f, syncInterval);
        Publish();
    }

    public void ServerPublishNow()
    {
        if (IsServer && IsSpawned) Publish();
    }

    private void Publish()
    {
        if (!IsServer || inventory == null) return;
        wood.Value = inventory.Wood;
        stone.Value = inventory.Stone;
        fiber.Value = inventory.Fiber;
        metal.Value = inventory.Metal;
        highQualityMetal.Value = inventory.HighQualityMetal;
        scrap.Value = inventory.Scrap;
    }

    private void OnAnyChanged(int previous, int current) { if (!IsServer) Apply(); }

    private void Apply()
    {
        if (IsServer || inventory == null) return;
        inventory.SetResourcesFromNetwork(wood.Value, stone.Value, fiber.Value, metal.Value, highQualityMetal.Value, scrap.Value);
    }
}
