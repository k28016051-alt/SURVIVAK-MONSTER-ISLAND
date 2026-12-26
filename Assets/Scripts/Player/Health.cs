using System.Collections;
using UnityEngine;

public class Health : MonoBehaviour
{
    [Header("Здоровье")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private bool destroyWhenHealthIsZero = false;

    [Header("Выпадение предметов")]
    [SerializeField] private bool dropMarkedItemsOnDeath = true;
    [SerializeField] private GameObject droppedItemPrefab;

    [Header("Возрождение")]
    [SerializeField] private bool enableRespawn = true;
    [SerializeField, Min(0f)] private float respawnDelay = 5f;
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private bool hidePlayerWhileDead = true;
    [SerializeField] private SurvivalNeeds survivalNeeds;
    [SerializeField, Range(0f, 100f)] private float hungerAfterRespawn = 65f;
    [SerializeField, Range(0f, 100f)] private float thirstAfterRespawn = 65f;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public bool IsDead { get; private set; }

    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private CharacterController characterController;
    private Renderer[] playerRenderers;
    private ThirdPersonPlayer movement;
    private PlayerInteractor interactor;
    private CombatArmor combatArmor;
    private OxygenSystem oxygenSystem;
    private Vector3 savedRespawnPosition;
    private Quaternion savedRespawnRotation;
    private bool hasSavedRespawnPoint;

    public bool HasCustomRespawnPoint => respawnPoint != null || hasSavedRespawnPoint;
    public Vector3 RespawnPosition => respawnPoint != null ? respawnPoint.position : savedRespawnPosition;
    public Quaternion RespawnRotation => respawnPoint != null ? respawnPoint.rotation : savedRespawnRotation;

    private void Awake()
    {
        CurrentHealth = maxHealth;
        initialPosition = transform.position;
        initialRotation = transform.rotation;
        characterController = GetComponent<CharacterController>();
        playerRenderers = GetComponentsInChildren<Renderer>(true);
        movement = GetComponent<ThirdPersonPlayer>();
        interactor = GetComponent<PlayerInteractor>();
        combatArmor = GetComponent<CombatArmor>();
        oxygenSystem = GetComponent<OxygenSystem>();
        if (survivalNeeds == null) survivalNeeds = GetComponent<SurvivalNeeds>();
    }

    public void TakeDamage(float damage) { TakeDamage(damage, null); }

    public void TakeDamage(float damage, GameObject attacker)
    {
        Unity.Netcode.NetworkObject networkObject = GetComponent<Unity.Netcode.NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned &&
            (networkObject.NetworkManager == null || !networkObject.NetworkManager.IsServer)) return;
        if (damage <= 0f || IsDead || CurrentHealth <= 0f) return;

        float finalDamage = combatArmor != null ? combatArmor.Absorb(damage) : damage;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - finalDamage);
        Debug.Log($"{name}: здоровье {CurrentHealth}/{maxHealth}");

        if (CurrentHealth <= 0f) Die(attacker);
    }

    private void Die(GameObject attacker)
    {
        if (IsDead) return;
        IsDead = true;

        PvPPlayerIdentity victimIdentity = GetComponent<PvPPlayerIdentity>();
        if (victimIdentity != null)
        {
            PvPPlayerIdentity killerIdentity = attacker != null ? attacker.GetComponent<PvPPlayerIdentity>() : null;
            PvPPlayerStats victimStats = GetComponent<PvPPlayerStats>();
            if (victimStats != null) victimStats.RecordDeath();
            if (killerIdentity != null && killerIdentity != victimIdentity)
            {
                PvPPlayerStats killerStats = killerIdentity.GetComponent<PvPPlayerStats>();
                if (killerStats != null) killerStats.RecordKill();
                PvPKillFeed.Report(killerIdentity.DisplayName, victimIdentity.DisplayName);
            }
            else PvPKillFeed.Report("Мир", victimIdentity.DisplayName);
        }

        if (dropMarkedItemsOnDeath)
        {
            ItemInventory inventory = GetComponent<ItemInventory>();
            if (inventory != null)
                inventory.DropItemsMarkedForDeath(transform.position, droppedItemPrefab);
        }

        if (destroyWhenHealthIsZero)
        {
            Destroy(gameObject);
            return;
        }

        if (characterController != null) characterController.enabled = false;
        if (hidePlayerWhileDead)
            foreach (Renderer r in playerRenderers) if (r != null) r.enabled = false;

        if (enableRespawn)
            StartCoroutine(RespawnRoutine());
        else
            Debug.Log("SURVIVAK: игрок погиб. Возрождение отключено.");
    }

    private IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(respawnDelay);

        Vector3 position = HasCustomRespawnPoint ? RespawnPosition : initialPosition;
        Quaternion rotation = HasCustomRespawnPoint ? RespawnRotation : initialRotation;

        transform.SetPositionAndRotation(position, rotation);
        CurrentHealth = maxHealth;
        if (survivalNeeds != null)
            survivalNeeds.SetNeeds(hungerAfterRespawn, thirstAfterRespawn);
        IsDead = false;

        if (hidePlayerWhileDead)
            foreach (Renderer r in playerRenderers) if (r != null) r.enabled = true;

        if (characterController != null) characterController.enabled = true;

        if (movement != null) movement.ClearMobileMoveInput();
        if (oxygenSystem != null) oxygenSystem.RefillOxygen();

        Debug.Log("SURVIVAK: игрок возродился.");
    }

    public void SetInitialSpawnPoint(Vector3 position, Quaternion rotation)
    {
        initialPosition = position;
        initialRotation = rotation;
    }

    public void SetRespawnPoint(Transform point)
    {
        if (point != null)
        {
            respawnPoint = point;
            savedRespawnPosition = point.position;
            savedRespawnRotation = point.rotation;
            hasSavedRespawnPoint = true;
        }
    }

    public void SetRespawnPoint(Vector3 position, Quaternion rotation)
    {
        respawnPoint = null;
        savedRespawnPosition = position;
        savedRespawnRotation = rotation;
        hasSavedRespawnPoint = true;
    }

    public void SetHealthForLoad(float value)
    {
        if (IsDead) return;
        CurrentHealth = Mathf.Clamp(value, 1f, maxHealth);
    }

    // Replicated visual/state mirror; gameplay damage and respawn remain server-owned.
    public void ApplyNetworkState(float value)
    {
        CurrentHealth = Mathf.Clamp(value, 0f, maxHealth);
        bool dead = CurrentHealth <= 0f;
        if (IsDead == dead) return;
        IsDead = dead;
        if (characterController != null) characterController.enabled = !dead;
        if (hidePlayerWhileDead)
            foreach (Renderer renderer in playerRenderers)
                if (renderer != null) renderer.enabled = !dead;
    }

    public void RestoreHealth(float amount)
    {
        Unity.Netcode.NetworkObject networkObject = GetComponent<Unity.Netcode.NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned &&
            (networkObject.NetworkManager == null || !networkObject.NetworkManager.IsServer)) return;
        if (amount <= 0f || IsDead) return;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
    }
}