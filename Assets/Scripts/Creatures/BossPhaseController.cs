using UnityEngine;

[RequireComponent(typeof(CreatureAI))]
public class BossPhaseController : MonoBehaviour
{
    [SerializeField] private float phaseTwoAt=.6f;
    [SerializeField] private float phaseThreeAt=.25f;
    [SerializeField] private float shockwaveRadius=7f;
    [SerializeField] private float phaseTwoDamage=12f;
    [SerializeField] private float phaseThreeDamage=22f;
    [SerializeField] private float abilityCooldown=12f;
    [SerializeField] private float phaseTwoScale=1.12f;
    [SerializeField] private float phaseThreeScale=1.25f;

    private CreatureAI creature;
    private int phase=1;
    private float nextAbility;
    private Vector3 baseScale;

    private void Awake(){creature=GetComponent<CreatureAI>();baseScale=transform.localScale;}
    private void Update()
    {
        if(creature==null || creature.IsDead)return;
        float ratio=creature.Health/Mathf.Max(1f,creature.MaxHealth);
        int nextPhase=ratio<=phaseThreeAt?3:(ratio<=phaseTwoAt?2:1);
        if(nextPhase>phase)
        {
            phase=nextPhase;
            transform.localScale=baseScale*(phase==3?phaseThreeScale:phaseTwoScale);
            Debug.Log(name+" перешёл в фазу босса "+phase);
        }
        if(phase>1 && Time.time>=nextAbility)
        {
            nextAbility=Time.time+abilityCooldown/(phase==3?1.5f:1f);
            Shockwave(phase==3?phaseThreeDamage:phaseTwoDamage);
        }
    }

    private void Shockwave(float damage)
    {
        Collider[] hits=Physics.OverlapSphere(transform.position,shockwaveRadius);
        foreach(Collider hit in hits)
        {
            Health player=hit.GetComponentInParent<Health>();
            if(player!=null && !player.IsDead && player.transform!=transform)
                player.TakeDamage(damage);
        }
    }

    private void OnDrawGizmosSelected(){Gizmos.color=new Color(1f,.2f,.1f,.8f);Gizmos.DrawWireSphere(transform.position,shockwaveRadius);}
}