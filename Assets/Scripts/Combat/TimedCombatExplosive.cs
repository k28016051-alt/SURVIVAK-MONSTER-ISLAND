using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class TimedCombatExplosive : MonoBehaviour
{
    private CombatItemData data;
    private GameObject owner;

    public void Initialize(CombatItemData item, float fuse)
    {
        Initialize(item, fuse, null);
    }

    public void Initialize(CombatItemData item, float fuse, GameObject source)
    {
        NetworkObject networkObject = GetComponent<NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned && (networkObject.NetworkManager == null || !networkObject.NetworkManager.IsServer)) return;
        data = item;
        owner = source;
        StartCoroutine(Detonate(Mathf.Max(0.1f, fuse)));
    }

    private IEnumerator Detonate(float fuse)
    {
        yield return new WaitForSeconds(fuse);
        NetworkObject networkObject = GetComponent<NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned && (networkObject.NetworkManager == null || !networkObject.NetworkManager.IsServer)) yield break;
        if(data!=null)
        {
            Collider[] hits=Physics.OverlapSphere(transform.position,Mathf.Max(1f,data.ExplosionRadius));
            foreach(Collider hit in hits)
            {
                if (owner != null && hit.transform.root == owner.transform.root) continue;
                PvPPlayerIdentity victimIdentity = hit.GetComponentInParent<PvPPlayerIdentity>();
                PvPPlayerIdentity ownerIdentity = owner != null ? owner.GetComponent<PvPPlayerIdentity>() : null;
                if (victimIdentity != null && (ownerIdentity == null || !ownerIdentity.CanDamage(victimIdentity))) continue;
                CreatureAI creature=hit.GetComponentInParent<CreatureAI>();
                if(creature!=null){creature.TakeDamage(data.Damage);continue;}
                Health health=hit.GetComponentInParent<Health>();
                if(health!=null)
                {
                    health.TakeDamage(data.Damage, owner);
                    NetworkPlayerAuthority targetAuthority = health.GetComponent<NetworkPlayerAuthority>();
                    if(targetAuthority!=null) targetAuthority.ServerSetHealth(health.CurrentHealth);
                    continue;
                }
                CombatStructureHealth structure=hit.GetComponentInParent<CombatStructureHealth>();
                if(structure!=null)structure.TakeDamage(data.Damage,data);
            }
        }
        if (networkObject != null && networkObject.IsSpawned)
        {
            if (networkObject.NetworkManager != null && networkObject.NetworkManager.IsServer) networkObject.Despawn(true);
        }
        else Destroy(gameObject);
    }
}
