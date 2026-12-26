using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(BuildableStructure))]
public class CombatStructureHealth : NetworkBehaviour
{
    [SerializeField, Min(1f)] private float maxHealth = 1000f;
    [SerializeField] private float currentHealth = 1000f;

    private readonly NetworkVariable<float> replicatedHealth = new NetworkVariable<float>(1000f,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public float CurrentHealth => IsSpawned ? replicatedHealth.Value : currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsDestroyed => currentHealth <= 0f;

    private void Awake()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        if (currentHealth <= 0f) currentHealth = maxHealth;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
    }

    public override void OnNetworkSpawn()
    {
        replicatedHealth.OnValueChanged += OnReplicatedHealthChanged;
        if (IsServer) replicatedHealth.Value = currentHealth;
        else currentHealth = replicatedHealth.Value;
    }

    public override void OnNetworkDespawn()
    {
        replicatedHealth.OnValueChanged -= OnReplicatedHealthChanged;
    }

    private void OnReplicatedHealthChanged(float previous, float current) { currentHealth = current; }

    private void SetCurrentHealth(float value)
    {
        currentHealth = Mathf.Clamp(value, 0f, maxHealth);
        if (IsSpawned && IsServer) replicatedHealth.Value = currentHealth;
    }

    public void TakeDamage(float amount, CombatItemData source)
    {
        NetworkObject networkObject = GetComponent<NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned &&
            (networkObject.NetworkManager == null || !networkObject.NetworkManager.IsServer)) return;
        if (IsDestroyed || amount <= 0f) return;

        TerritoryCupboard[] cupboards = FindObjectsByType<TerritoryCupboard>(FindObjectsSortMode.None);
        foreach (TerritoryCupboard cupboard in cupboards)
        {
            if (cupboard != null && !cupboard.IsRaidAllowedAt(transform.position))
            {
                Debug.Log("SURVIVAK: рейд сейчас закрыт — территория защищена шкафом.");
                return;
            }
        }

        BuildableStructure piece = GetComponent<BuildableStructure>();
        float multiplier = source != null ? source.StructureDamageMultiplier : 1f;

        if (piece != null)
        {
            switch (piece.Tier)
            {
                case BuildableStructure.MaterialTier.Wood: multiplier *= 1f; break;
                case BuildableStructure.MaterialTier.Stone: multiplier *= 0.55f; break;
                case BuildableStructure.MaterialTier.Metal: multiplier *= 0.25f; break;
                case BuildableStructure.MaterialTier.HighQualityMetal: multiplier *= 0.1f; break;
            }
        }

        SetCurrentHealth(currentHealth - amount * multiplier);
        if (currentHealth <= 0f) DestroyOrDespawn(networkObject);
    }

    /// <summary>Урон от отсутствия содержания базы.</summary>
    public void ApplyUpkeepDecay(float amount)
    {
        NetworkObject networkObject = GetComponent<NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned &&
            (networkObject.NetworkManager == null || !networkObject.NetworkManager.IsServer)) return;
        if (IsDestroyed || amount <= 0f) return;
        SetCurrentHealth(currentHealth - amount);
        if (currentHealth <= 0f) DestroyOrDespawn(networkObject);
    }

    private void DestroyOrDespawn(NetworkObject networkObject)
    {
        if (networkObject != null && networkObject.IsSpawned) networkObject.Despawn(true);
        else Destroy(gameObject);
    }

    public void Repair(float amount)
    {
        if (amount > 0f && !IsDestroyed) SetCurrentHealth(currentHealth + amount);
    }

    /// <summary>Восстанавливает прочность из локального сохранения.</summary>
    public void SetHealthForLoad(float savedHealth)
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        SetCurrentHealth(Mathf.Clamp(savedHealth, 1f, maxHealth));
    }
}
