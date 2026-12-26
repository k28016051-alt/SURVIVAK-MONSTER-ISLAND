using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class TimedCombatExplosive : MonoBehaviour
{
    private CombatItemData data;
    public void Initialize(CombatItemData item,float fuse)
    {
        NetworkObject networkObject = GetComponent<NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned && !networkObject.IsServer) return;
        data=item;
        StartCoroutine(Detonate(Mathf.Max(0.1f,fuse)));
    }

    private IEnumerator Detonate(float fuse)
    {
        yield return new WaitForSeconds(fuse);
        NetworkObject networkObject = GetComponent<NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned && !networkObject.IsServer) yield break;
        if(data!=null)
        {
            Collider[] hits=Physics.OverlapSphere(transform.position,Mathf.Max(1f,data.ExplosionRadius));
            foreach(Collider hit in hits)
            {
                CreatureAI creature=hit.GetComponentInParent<CreatureAI>();
                if(creature!=null){creature.TakeDamage(data.Damage);continue;}
                Health health=hit.GetComponentInParent<Health>();
                if(health!=null){health.TakeDamage(data.Damage);continue;}
                CombatStructureHealth structure=hit.GetComponentInParent<CombatStructureHealth>();
                if(structure!=null)structure.TakeDamage(data.Damage,data);
            }
        }
        if (networkObject != null && networkObject.IsSpawned)
        {
            if (networkObject.IsServer) networkObject.Despawn(true);
        }
        else Destroy(gameObject);
    }
}
