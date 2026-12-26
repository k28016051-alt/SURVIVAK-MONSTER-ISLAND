using UnityEngine;

/// <summary>Автоматическая локальная турель. В сетевой игре атаки должны подтверждаться сервером.</summary>
public class AutomatedTurret : MonoBehaviour
{
    [Header("Режим")]
    [SerializeField] private bool premium;
    [SerializeField] private bool targetCreatures = true;
    [SerializeField] private bool targetPlayers;
    [Header("Характеристики")]
    [SerializeField, Min(1f)] private float range = 18f;
    [SerializeField, Min(0.1f)] private float damage = 8f;
    [SerializeField, Min(0.05f)] private float shotsPerSecond = 1f;
    [SerializeField] private Transform muzzle;
    [SerializeField] private LayerMask lineOfSightMask = ~0;

    private float nextShot;
    public bool IsPremium => premium;

    public void Configure(bool isPremium)
    {
        premium = isPremium;
        range = premium ? 32f : 18f;
        damage = premium ? 24f : 8f;
        shotsPerSecond = premium ? 1.5f : 0.7f;
    }

    private void Update()
    {
        if (Time.time < nextShot) return;
        Transform target = FindTarget();
        if (target == null) return;

        Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up;
        Vector3 direction = (target.position - origin).normalized;
        if (Physics.Raycast(origin, direction, out RaycastHit hit, range, lineOfSightMask, QueryTriggerInteraction.Ignore))
        {
            CreatureAI creature = hit.collider.GetComponentInParent<CreatureAI>();
            if (creature != null && targetCreatures)
            {
                creature.TakeDamage(damage);
                nextShot = Time.time + 1f / shotsPerSecond;
                return;
            }

            Health health = hit.collider.GetComponentInParent<Health>();
            if (health != null && targetPlayers)
            {
                health.TakeDamage(damage);
                nextShot = Time.time + 1f / shotsPerSecond;
            }
        }
    }

    private Transform FindTarget()
    {
        float bestDistance = range;
        Transform best = null;

        if (targetCreatures)
        {
            CreatureAI[] creatures = FindObjectsByType<CreatureAI>(FindObjectsSortMode.None);
            foreach (CreatureAI creature in creatures)
            {
                if (creature == null || creature.IsDead) continue;
                float distance = Vector3.Distance(transform.position, creature.transform.position);
                if (distance < bestDistance) { bestDistance = distance; best = creature.transform; }
            }
        }

        if (targetPlayers)
        {
            Health[] players = FindObjectsByType<Health>(FindObjectsSortMode.None);
            foreach (Health player in players)
            {
                if (player == null || player.IsDead) continue;
                float distance = Vector3.Distance(transform.position, player.transform.position);
                if (distance < bestDistance) { bestDistance = distance; best = player.transform; }
            }
        }

        return best;
    }
}
