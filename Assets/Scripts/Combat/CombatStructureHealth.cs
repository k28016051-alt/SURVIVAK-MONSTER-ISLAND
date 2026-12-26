using UnityEngine;

[RequireComponent(typeof(BuildableStructure))]
public class CombatStructureHealth : MonoBehaviour
{
    [SerializeField,Min(1f)] private float maxHealth=1000f;
    [SerializeField] private float currentHealth=1000f;
    public float CurrentHealth=>currentHealth;
    public float MaxHealth=>maxHealth;
    public bool IsDestroyed=>currentHealth<=0f;

    private void Awake(){if(currentHealth<=0f)currentHealth=maxHealth;}

    public void TakeDamage(float amount,CombatItemData source)
    {
        if(IsDestroyed || amount<=0f)return;
        BuildableStructure piece=GetComponent<BuildableStructure>();
        float multiplier=source!=null?source.StructureDamageMultiplier:1f;
        if(piece!=null)
        {
            switch(piece.Tier)
            {
                case BuildableStructure.MaterialTier.Wood: multiplier*=1f; break;
                case BuildableStructure.MaterialTier.Stone: multiplier*=0.55f; break;
                case BuildableStructure.MaterialTier.Metal: multiplier*=0.25f; break;
                case BuildableStructure.MaterialTier.HighQualityMetal: multiplier*=0.1f; break;
            }
        }
        currentHealth=Mathf.Max(0f,currentHealth-amount*multiplier);
        if(currentHealth<=0f)Destroy(gameObject);
    }

    public void Repair(float amount){if(amount>0f && !IsDestroyed)currentHealth=Mathf.Min(maxHealth,currentHealth+amount);}
}
