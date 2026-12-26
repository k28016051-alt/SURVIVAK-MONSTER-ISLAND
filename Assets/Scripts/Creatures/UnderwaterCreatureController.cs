using UnityEngine;
using Unity.Netcode;

/// <summary>Плавание, бой, команды и босс-поведение подводных существ.</summary>
[DisallowMultipleComponent]
public class UnderwaterCreatureController : MonoBehaviour
{
    public enum Temperament { Passive, Defensive, Predator }
    public enum PetCommand { Follow, Stay, Attack }

    [Header("Поведение")]
    [SerializeField] private Temperament temperament = Temperament.Passive;
    [SerializeField, Min(0.1f)] private float swimSpeed = 2.2f;
    [SerializeField, Min(1f)] private float wanderRadius = 9f;
    [SerializeField, Min(1f)] private float detectionRange = 10f;
    [SerializeField, Min(0.1f)] private float attackRange = 2f;
    [SerializeField, Min(0f)] private float attackDamage = 8f;
    [SerializeField, Min(0.2f)] private float attackCooldown = 2.5f;
    [SerializeField, Min(0.2f)] private float followDistance = 3f;

    [Header("Здоровье существа")]
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField] private bool isLeviathanBoss;
    [SerializeField, Min(1f)] private float bossShockwaveRadius = 12f;
    [SerializeField, Min(0f)] private float bossShockwaveDamage = 28f;
    [SerializeField, Min(0.2f)] private float bossAbilityCooldown = 12f;

    [Header("Границы воды")]
    [SerializeField] private float waterSurfaceHeight;
    [SerializeField, Min(0.2f)] private float minimumDepth = 2f;
    [SerializeField, Min(0.2f)] private float maximumDepth = 22f;

    private bool isTamed;
    private Transform owner;
    private Transform target;
    private Vector3 wanderTarget;
    private float nextWanderTime;
    private float nextAttackTime;
    private float nextBossAbilityTime;
    private float currentHealth;
    private PetCommand petCommand = PetCommand.Follow;

    public bool IsTamed => isTamed;
    public bool IsLeviathanBoss => isLeviathanBoss;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public PetCommand CurrentCommand => petCommand;

    private void Awake()
    {
        currentHealth = maxHealth;
        if (isLeviathanBoss)
        {
            temperament = Temperament.Predator;
            detectionRange = Mathf.Max(detectionRange, 24f);
            attackDamage = Mathf.Max(attackDamage, 30f);
            attackCooldown = Mathf.Max(attackCooldown, 2.5f);
        }
    }

    public void ConfigureWater(float surfaceHeight, float minDepth, float maxDepth)
    {
        waterSurfaceHeight = surfaceHeight;
        minimumDepth = Mathf.Max(0.2f, minDepth);
        maximumDepth = Mathf.Max(minimumDepth + 0.2f, maxDepth);
        ChooseWanderTarget();
    }

    public void SetTamed(Transform newOwner)
    {
        isTamed = true;
        owner = newOwner;
        petCommand = PetCommand.Follow;
        target = null;
    }

    public void SetPetCommand(PetCommand command)
    {
        if (!isTamed) return;
        petCommand = command;
        target = null;
        if (command == PetCommand.Attack) FindPetEnemy();
        Debug.Log(name + ": команда питомца — " + command);
    }

    public void TakeDamage(float amount)
    {
        NetworkObject networkObject = GetComponent<NetworkObject>();
        if ((networkObject != null && networkObject.IsSpawned && !networkObject.IsServer) ||
            isTamed || amount <= 0f || currentHealth <= 0f) return;
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        if (currentHealth <= 0f)
        {
            Debug.Log(name + " побеждён.");
            if (networkObject != null && networkObject.IsSpawned && networkObject.IsServer)
                networkObject.Despawn(true);
            else Destroy(gameObject);
        }
    }

    private void Update()
    {
        NetworkObject networkObject = GetComponent<NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned && !networkObject.IsServer) return;

        if (isTamed)
        {
            UpdatePet();
            return;
        }

        if (temperament == Temperament.Predator || temperament == Temperament.Defensive)
            FindPlayerTarget();

        if (target != null)
        {
            float distance = Vector3.Distance(transform.position, target.position);
            if (distance > attackRange) MoveTowards(target.position);
            else if (Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + attackCooldown;
                Health health = target.GetComponent<Health>();
                if (health != null) health.TakeDamage(attackDamage);
                if (isLeviathanBoss) TryBossShockwave();
            }
            return;
        }

        if (Time.time >= nextWanderTime || Vector3.Distance(transform.position, wanderTarget) < 1f)
            ChooseWanderTarget();
        MoveTowards(wanderTarget);
    }

    private void FindPlayerTarget()
    {
        if (target != null && target.gameObject.activeInHierarchy &&
            Vector3.Distance(transform.position, target.position) <= detectionRange * 1.4f)
            return;

        target = null;
        Health[] players = FindObjectsByType<Health>(FindObjectsSortMode.None);
        float bestDistance = detectionRange;
        foreach (Health health in players)
        {
            if (health == null || health.IsDead) continue;
            ThirdPersonPlayer swimmer = health.GetComponent<ThirdPersonPlayer>();
            if (swimmer == null || !swimmer.IsSwimming) continue;
            float distance = Vector3.Distance(transform.position, health.transform.position);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                target = health.transform;
            }
        }

        if (temperament == Temperament.Defensive && target != null &&
            Vector3.Distance(transform.position, target.position) > 4f)
            target = null;
    }

    private void TryBossShockwave()
    {
        if (Time.time < nextBossAbilityTime) return;
        nextBossAbilityTime = Time.time + bossAbilityCooldown;
        Collider[] hits = Physics.OverlapSphere(transform.position, bossShockwaveRadius);
        foreach (Collider hit in hits)
        {
            Health health = hit.GetComponentInParent<Health>();
            if (health == null || health.IsDead) continue;
            ThirdPersonPlayer swimmer = health.GetComponent<ThirdPersonPlayer>();
            if (swimmer != null && swimmer.IsSwimming)
                health.TakeDamage(bossShockwaveDamage);
        }
        Debug.Log(name + " выпустил подводную ударную волну!");
    }

    private void UpdatePet()
    {
        if (owner == null) return;
        if (petCommand == PetCommand.Stay) return;

        if (petCommand == PetCommand.Follow)
        {
            Vector3 followPoint = owner.position - Vector3.up * 1.2f;
            if (Vector3.Distance(transform.position, followPoint) > followDistance)
                MoveTowards(followPoint);
            return;
        }

        if (target == null || !target.gameObject.activeInHierarchy ||
            Vector3.Distance(target.position, owner.position) > 18f)
            FindPetEnemy();

        if (target != null)
        {
            float distance = Vector3.Distance(transform.position, target.position);
            if (distance > attackRange) MoveTowards(target.position);
            else if (Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + attackCooldown;
                UnderwaterCreatureController underwaterEnemy = target.GetComponent<UnderwaterCreatureController>();
                if (underwaterEnemy != null) underwaterEnemy.TakeDamage(attackDamage);
                else
                {
                    CreatureAI creatureEnemy = target.GetComponent<CreatureAI>();
                    if (creatureEnemy != null) creatureEnemy.TakeDamage(attackDamage);
                }
            }
        }
        else if (Vector3.Distance(transform.position, owner.position) > 5f)
            MoveTowards(owner.position);
    }

    private void FindPetEnemy()
    {
        target = null;
        if (owner == null) return;
        Collider[] hits = Physics.OverlapSphere(owner.position, 14f);
        float bestDistance = float.MaxValue;
        foreach (Collider hit in hits)
        {
            UnderwaterCreatureController enemy = hit.GetComponentInParent<UnderwaterCreatureController>();
            if (enemy != null && enemy != this && !enemy.IsTamed &&
                enemy.CurrentHealth > 0f)
            {
                float distance = Vector3.Distance(transform.position, enemy.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    target = enemy.transform;
                }
                continue;
            }

            CreatureAI landEnemy = hit.GetComponentInParent<CreatureAI>();
            if (landEnemy != null && !landEnemy.IsDead)
            {
                DinosaurTaming landTaming = landEnemy.GetComponent<DinosaurTaming>();
                if (landTaming != null && landTaming.IsTamed) continue;
                float distance = Vector3.Distance(transform.position, landEnemy.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    target = landEnemy.transform;
                }
            }
        }
    }

    private void ChooseWanderTarget()
    {
        Vector2 offset = Random.insideUnitCircle * wanderRadius;
        float depth = Random.Range(minimumDepth, maximumDepth);
        wanderTarget = transform.position + new Vector3(offset.x, 0f, offset.y);
        wanderTarget.y = waterSurfaceHeight - depth;
        nextWanderTime = Time.time + Random.Range(3f, 7f);
    }

    private void MoveTowards(Vector3 destination)
    {
        destination.y = Mathf.Clamp(destination.y,
            waterSurfaceHeight - maximumDepth, waterSurfaceHeight - minimumDepth);
        Vector3 delta = destination - transform.position;
        if (delta.sqrMagnitude < 0.01f) return;

        Vector3 direction = delta.normalized;
        transform.position = Vector3.MoveTowards(transform.position, destination,
            swimSpeed * Time.deltaTime);

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotation, Time.deltaTime * 3f);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = isLeviathanBoss ? Color.red : new Color(0.1f, 0.7f, 0.95f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, isLeviathanBoss ? bossShockwaveRadius : detectionRange);
    }
}
