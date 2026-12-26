using UnityEngine;

public class CreatureAI : MonoBehaviour
{
    public enum CreatureRole { Passive, Defensive, Predator, Boss }
    [SerializeField] private CreatureProfile profile;
    [SerializeField] private CreatureLootTable lootTable;
    [SerializeField] private bool dropLootWhenKilled = true;
    private CreatureCombatAbilities specialAbilities;

    [Header("Тип существа")]
    [SerializeField] private CreatureRole role=CreatureRole.Predator;
    [SerializeField] private float maxHealth=120f;
    [SerializeField] private float moveSpeed=3f;
    [SerializeField] private float detectionRange=12f;
    [SerializeField] private float attackRange=2.2f;
    [SerializeField] private float damage=12f;
    [SerializeField] private float attackCooldown=2f;
    [SerializeField] private float wanderRadius=8f;
    [SerializeField] private float bossDamageMultiplier=2f;

    private float health;
    private float nextAttack;
    private float nextWander;
    private Vector3 wanderTarget;
    private Transform target;
    private bool dead;
    private DinosaurEquipment equipment;
    private bool isCompanion;
    private Transform companionOwner;
    private PetCompanionController.Command companionCommand;
    private float nextPetAttack;

    public bool IsDead=>dead;
    public float Health=>health;
    public float MaxHealth=>maxHealth;

    private void Awake()
    {
        if(profile!=null)
        {
            role=profile.role; maxHealth=profile.health; moveSpeed=profile.moveSpeed;
            detectionRange=profile.detectionRange; attackRange=profile.attackRange;
            damage=profile.damage; attackCooldown=profile.attackCooldown;
            if(lootTable==null)lootTable=profile.lootTable;
        }
        health=maxHealth;
        specialAbilities=GetComponent<CreatureCombatAbilities>();
        equipment=GetComponent<DinosaurEquipment>();
        ChooseWanderTarget();
    }

    private void Start()
    {
        CreatureGenetics genes=GetComponent<CreatureGenetics>();
        if(genes!=null)ApplyGeneticModifiers(genes);
    }

    private void Update()
    {
        Unity.Netcode.NetworkObject networkObject = GetComponent<Unity.Netcode.NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned && !networkObject.IsServer) return;
        if(dead)return;
        if(isCompanion){UpdateCompanion();return;}
        FindTarget();
        if(target!=null)
        {
            float distance=Vector3.Distance(transform.position,target.position);
            if(distance>attackRange) MoveTowards(target.position);
            else if(Time.time>=nextAttack) AttackTarget();
        }
        else
        {
            if(Time.time>=nextWander)ChooseWanderTarget();
            MoveTowards(wanderTarget);
        }
    }

    private void FindTarget()
    {
        if(target!=null && Vector3.Distance(transform.position,target.position)<=detectionRange*1.5f)return;
        target=null;
        if(role==CreatureRole.Passive)return;
        Collider[] hits=Physics.OverlapSphere(transform.position,detectionRange);
        float best=float.MaxValue;
        foreach(Collider hit in hits)
        {
            Health player=hit.GetComponentInParent<Health>();
            if(player==null || player.IsDead || player.transform==transform)continue;
            float d=Vector3.Distance(transform.position,player.transform.position);
            if(d<best){best=d;target=player.transform;}
        }
        if(role==CreatureRole.Defensive && target!=null && Vector3.Distance(transform.position,target.position)>4f)target=null;
    }

    private void MoveTowards(Vector3 destination)
    {
        Vector3 flat=destination-transform.position; flat.y=0;
        if(flat.sqrMagnitude<.3f)return;
        Vector3 direction=flat.normalized;
        transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(direction),Time.deltaTime*5f);
        transform.position+=direction*moveSpeed*Time.deltaTime;
    }

    private void AttackTarget()
    {
        nextAttack=Time.time+attackCooldown;
        if(target==null)return;
        CreatureAnimationDriver animationDriver=GetComponent<CreatureAnimationDriver>();
        if(animationDriver!=null)animationDriver.TriggerAttack();
        if(specialAbilities!=null && specialAbilities.TryUse(target)) return;
        Health h=target.GetComponent<Health>();
        if(h!=null)h.TakeDamage(role==CreatureRole.Boss?damage*bossDamageMultiplier:damage);
    }

    private void ChooseWanderTarget()
    {
        Vector2 random=Random.insideUnitCircle*wanderRadius;
        wanderTarget=transform.position+new Vector3(random.x,0,random.y);
        nextWander=Time.time+Random.Range(3f,7f);
    }

    public void ConfigureCompanion(Transform owner,PetCompanionController.Command command)
    {
        isCompanion=owner!=null;
        companionOwner=owner;
        companionCommand=command;
        target=null;
    }

    public void SetCompanionCommand(PetCompanionController.Command command){companionCommand=command;target=null;}

    private void UpdateCompanion()
    {
        if(companionOwner==null)return;
        if(companionCommand==PetCompanionController.Command.Stay || companionCommand==PetCompanionController.Command.Gather)return;
        if(companionCommand==PetCompanionController.Command.Follow)
        {
            if(Vector3.Distance(transform.position,companionOwner.position)>2.8f)MoveTowards(companionOwner.position);
            return;
        }
        if(target==null || !target.gameObject.activeInHierarchy || Vector3.Distance(target.position,companionOwner.position)>10f)
            FindCompanionEnemy();
        if(target!=null)
        {
            float distance=Vector3.Distance(transform.position,target.position);
            if(distance>attackRange)MoveTowards(target.position);
            else if(Time.time>=nextPetAttack)
            {
                nextPetAttack=Time.time+attackCooldown;
                CreatureAI enemy=target.GetComponent<CreatureAI>();
                if(enemy!=null)enemy.TakeDamage(damage);
            }
        }
        else if(Vector3.Distance(transform.position,companionOwner.position)>4f)MoveTowards(companionOwner.position);
    }

    private void FindCompanionEnemy()
    {
        target=null;
        Collider[] hits=Physics.OverlapSphere(companionOwner.position,8f);
        float best=float.MaxValue;
        foreach(Collider hit in hits)
        {
            CreatureAI enemy=hit.GetComponentInParent<CreatureAI>();
            if(enemy==null || enemy==this || enemy.IsDead)continue;
            DinosaurTaming tame=enemy.GetComponent<DinosaurTaming>();
            if(tame!=null && tame.IsTamed)continue;
            float distance=Vector3.Distance(transform.position,enemy.transform.position);
            if(distance<best){best=distance;target=enemy.transform;}
        }
    }

    public void ApplyProgressionBonuses(float healthBonus,float damageBonus,float speedBonus)
    {
        maxHealth+=Mathf.Max(0,healthBonus);
        health=Mathf.Min(maxHealth,health+Mathf.Max(0,healthBonus));
        damage+=Mathf.Max(0,damageBonus);
        moveSpeed+=Mathf.Max(0,speedBonus);
    }

    public void ApplyGeneticModifiers(CreatureGenetics genes)
    {
        if(genes==null)return;
        maxHealth*=genes.HealthMultiplier;
        health=maxHealth;
        damage*=genes.DamageMultiplier;
        moveSpeed*=genes.SpeedMultiplier;
    }

    public void TakeDamage(float amount)
    {
        Unity.Netcode.NetworkObject networkObject = GetComponent<Unity.Netcode.NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned &&
            (networkObject.NetworkManager == null || !networkObject.NetworkManager.IsServer)) return;
        if(dead || amount<=0)return;
        float finalDamage=equipment!=null?equipment.AbsorbDamage(amount):amount;
        health=Mathf.Max(0,health-finalDamage);
        if(health<=0)
        {
            dead=true;
            if(dropLootWhenKilled && !isCompanion && lootTable!=null)
                lootTable.DropAt(transform.position);

            CreatureAnimationDriver animationDriver=GetComponent<CreatureAnimationDriver>();
            if(animationDriver!=null)animationDriver.TriggerDeath();
            Unity.Netcode.NetworkObject networkObject = GetComponent<Unity.Netcode.NetworkObject>();
            if (networkObject != null && networkObject.IsSpawned && networkObject.IsServer)
                networkObject.Despawn(true);
            else if (networkObject == null || !networkObject.IsSpawned)
            {
                if (animationDriver == null) gameObject.SetActive(false);
            }
        }
    }

    private void OnDrawGizmosSelected(){Gizmos.color=Color.red;Gizmos.DrawWireSphere(transform.position,detectionRange);}
}