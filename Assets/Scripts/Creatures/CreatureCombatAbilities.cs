using UnityEngine;

public class CreatureCombatAbilities : MonoBehaviour
{
    public enum AbilityType { None, FireBreath, PoisonCloud, Charge, Roar }
    [SerializeField] private AbilityType ability=AbilityType.None;
    [SerializeField] private float range=6f;
    [SerializeField] private float damage=18f;
    [SerializeField] private float cooldown=8f;
    [SerializeField] private float roarRadius=10f;
    [SerializeField] private float chargeDistance=5f;
    [SerializeField] private Transform attackOrigin;
    [SerializeField] private LayerMask targetLayers=~0;
    private float nextUse;

    public bool TryUse(Transform target)
    {
        if(target==null || ability==AbilityType.None || Time.time<nextUse)return false;
        float distance=Vector3.Distance(transform.position,target.position);
        if(distance>range && ability!=AbilityType.Charge && ability!=AbilityType.Roar)return false;
        nextUse=Time.time+cooldown;
        Vector3 origin=attackOrigin!=null?attackOrigin.position:transform.position+Vector3.up;
        switch(ability)
        {
            case AbilityType.FireBreath:
            case AbilityType.PoisonCloud:
                Collider[] hits=Physics.OverlapSphere(origin,range,targetLayers);
                foreach(Collider hit in hits)
                {
                    Health h=hit.GetComponentInParent<Health>();
                    if(h!=null && !h.IsDead)h.TakeDamage(damage);
                }
                break;
            case AbilityType.Charge:
                Vector3 direction=(target.position-transform.position).normalized;
                transform.position+=direction*chargeDistance;
                Health charged=target.GetComponent<Health>();
                if(charged!=null)charged.TakeDamage(damage*1.5f);
                break;
            case AbilityType.Roar:
                Collider[] nearby=Physics.OverlapSphere(transform.position,roarRadius,targetLayers);
                foreach(Collider hit in nearby)
                {
                    Health h=hit.GetComponentInParent<Health>();
                    if(h!=null && !h.IsDead)h.TakeDamage(damage*.5f);
                }
                break;
        }
        return true;
    }

    private void OnDrawGizmosSelected(){Gizmos.color=Color.yellow;Gizmos.DrawWireSphere(transform.position,range);}
}