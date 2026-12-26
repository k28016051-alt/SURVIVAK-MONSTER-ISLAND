using UnityEngine;
[DisallowMultipleComponent]
public class GodzillaBossController : MonoBehaviour
{
    [Header("Способности")]
    [SerializeField, Min(1f)] private float detectionRange = 55f;
    [SerializeField, Min(1f)] private float atomicBreathRange = 32f;
    [SerializeField, Min(1f)] private float atomicBreathDamage = 95f;
    [SerializeField, Min(1f)] private float tailRange = 11f;
    [SerializeField, Min(1f)] private float tailDamage = 65f;
    [SerializeField, Min(1f)] private float stompRadius = 18f;
    [SerializeField, Min(1f)] private float stompDamage = 48f;
    [SerializeField, Min(1f)] private float roarRadius = 26f;
    [SerializeField] private float breathCooldown = 14f;
    [SerializeField] private float tailCooldown = 7f;
    [SerializeField] private float stompCooldown = 11f;
    [SerializeField] private float roarCooldown = 20f;
    [SerializeField] private LayerMask targetLayers = ~0;
    [SerializeField] private Transform breathOrigin;
    [SerializeField] private bool serverOnlyWhenNetworked = true;
    private float nextBreath, nextTail, nextStomp, nextRoar;
    private CreatureAI creature;
    private Transform target;
    private void Awake() { creature = GetComponent<CreatureAI>(); }
    private void Update()
    {
        if (creature != null && creature.IsDead) return;
        Unity.Netcode.NetworkObject net = GetComponent<Unity.Netcode.NetworkObject>();
        if (serverOnlyWhenNetworked && net != null && net.IsSpawned && !net.IsServer) return;
        FindTarget();
        if (target == null) return;
        float distance = Vector3.Distance(transform.position, target.position);
        FaceTarget();
        if (distance <= atomicBreathRange && Time.time >= nextBreath) AtomicBreath();
        else if (distance <= tailRange && Time.time >= nextTail) TailSweep();
        else if (distance <= stompRadius && Time.time >= nextStomp) GroundStomp();
        else if (distance <= roarRadius && Time.time >= nextRoar) TitanRoar();
    }
    private void FindTarget()
    {
        if (target != null && target.gameObject.activeInHierarchy && Vector3.Distance(transform.position, target.position) <= detectionRange) return;
        target = null;
        Health[] players = FindObjectsByType<Health>(FindObjectsSortMode.None);
        float best = detectionRange;
        foreach (Health player in players)
        {
            if (player == null || player.IsDead) continue;
            float d = Vector3.Distance(transform.position, player.transform.position);
            if (d < best) { best = d; target = player.transform; }
        }
    }
    private void FaceTarget()
    {
        Vector3 direction = target.position - transform.position; direction.y = 0f;
        if (direction.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 2f);
    }
    private void AtomicBreath()
    {
        nextBreath = Time.time + breathCooldown;
        Vector3 origin = breathOrigin != null ? breathOrigin.position : transform.position + Vector3.up * 3f;
        Vector3 direction = (target.position - origin).normalized;
        if (Physics.SphereCast(origin, 2.2f, direction, out RaycastHit hit, atomicBreathRange, targetLayers, QueryTriggerInteraction.Ignore)) DamageHealth(hit.collider, atomicBreathDamage);
        Collider[] splash = Physics.OverlapSphere(target.position, 4f, targetLayers);
        foreach (Collider c in splash) DamageHealth(c, atomicBreathDamage * .35f);
    }
    private void TailSweep()
    {
        nextTail = Time.time + tailCooldown;
        Collider[] hits = Physics.OverlapSphere(transform.position + transform.forward * 3f, tailRange, targetLayers);
        foreach (Collider c in hits) if (c.GetComponentInParent<Health>() != null) DamageHealth(c, tailDamage);
    }
    private void GroundStomp()
    {
        nextStomp = Time.time + stompCooldown;
        Collider[] hits = Physics.OverlapSphere(transform.position, stompRadius, targetLayers);
        foreach (Collider c in hits) if (c.GetComponentInParent<Health>() != null) DamageHealth(c, stompDamage);
    }
    private void TitanRoar()
    {
        nextRoar = Time.time + roarCooldown;
        Collider[] hits = Physics.OverlapSphere(transform.position, roarRadius, targetLayers);
        foreach (Collider c in hits)
        {
            Health h = c.GetComponentInParent<Health>();
            if (h != null && !h.IsDead) h.TakeDamage(12f);
        }
    }
    private static void DamageHealth(Collider collider, float damage)
    {
        Health h = collider.GetComponentInParent<Health>();
        if (h != null && !h.IsDead) h.TakeDamage(damage);
        CreatureAI otherCreature = collider.GetComponentInParent<CreatureAI>();
        if (otherCreature != null && !otherCreature.IsDead) otherCreature.TakeDamage(damage);
        CombatStructureHealth structure = collider.GetComponentInParent<CombatStructureHealth>();
        if (structure != null) structure.TakeDamage(damage, null);
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red; Gizmos.DrawWireSphere(transform.position, stompRadius);
    }
}