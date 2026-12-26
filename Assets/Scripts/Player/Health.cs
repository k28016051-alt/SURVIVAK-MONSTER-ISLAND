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

    public void TakeDamage(float damage)
    {
        if (damage <= 0f || IsDead || CurrentHealth <= 0f) return;

        float finalDamage = combatArmor != null ? combatArmor.Absorb(damage) : damage;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - finalDamage);
        Debug.Log($"{name}: здоровье {CurrentHealth}/{maxHealth}");

        if (CurrentHealth <= 0f) Die();
    }

    private void Die()
    {
        if (IsDead) return;
        IsDead = true;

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

        Vector3 position = respawnPoint != null ? respawnPoint.position : initialPosition;
        Quaternion rotation = respawnPoint != null ? respawnPoint.rotation : initialRotation;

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

    public void SetRespawnPoint(Transform point)
    {
        if (point != null) respawnPoint = point;
    }

    public void SetHealthForLoad(float value)
    {
        if (IsDead) return;
        CurrentHealth = Mathf.Clamp(value, 1f, maxHealth);
    }

    public void RestoreHealth(float amount)
    {
        if (amount <= 0f || IsDead) return;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
    }
}