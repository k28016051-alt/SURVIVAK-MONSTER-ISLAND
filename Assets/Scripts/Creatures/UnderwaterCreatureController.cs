using UnityEngine;

/// <summary>Простое трёхмерное плавание дикого и прирученного существа.</summary>
[DisallowMultipleComponent]
public class UnderwaterCreatureController : MonoBehaviour
{
    public enum Temperament { Passive, Defensive, Predator }

    [Header("Поведение")]
    [SerializeField] private Temperament temperament = Temperament.Passive;
    [SerializeField, Min(0.1f)] private float swimSpeed = 2.2f;
    [SerializeField, Min(1f)] private float wanderRadius = 9f;
    [SerializeField, Min(1f)] private float detectionRange = 10f;
    [SerializeField, Min(0.1f)] private float attackRange = 2f;
    [SerializeField, Min(0f)] private float attackDamage = 8f;
    [SerializeField, Min(0.2f)] private float attackCooldown = 2.5f;
    [SerializeField, Min(0.2f)] private float followDistance = 3f;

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

    public bool IsTamed => isTamed;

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
        target = null;
    }

    private void Start()
    {
        ChooseWanderTarget();
    }

    private void Update()
    {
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

    private void UpdatePet()
    {
        if (owner == null) return;
        Vector3 followPoint = owner.position - Vector3.up * 1.2f;
        if (Vector3.Distance(transform.position, followPoint) > followDistance)
            MoveTowards(followPoint);
        else
            target = null;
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
        Gizmos.color = new Color(0.1f, 0.7f, 0.95f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}
