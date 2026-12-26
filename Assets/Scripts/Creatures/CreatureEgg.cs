using System.Collections;
using UnityEngine;

public class CreatureEgg : MonoBehaviour
{
    [SerializeField] private GameObject hatchlingPrefab;
    [SerializeField,Min(1f)] private float incubationSeconds=300f;
    [SerializeField] private bool beginOnSpawn=true;
    private CreatureGenetics parentA;
    private CreatureGenetics parentB;
    private bool incubating;

    public void SetParents(CreatureGenetics first,CreatureGenetics second)
    {
        parentA=first;
        parentB=second;
    }

    private void Start(){if(beginOnSpawn)BeginIncubation();}

    public bool BeginIncubation()
    {
        if(incubating || hatchlingPrefab==null)return false;
        incubating=true;
        StartCoroutine(Hatch());
        return true;
    }

    private IEnumerator Hatch()
    {
        yield return new WaitForSeconds(incubationSeconds);
        GameObject baby=Instantiate(hatchlingPrefab,transform.position,transform.rotation);
        CreatureGenetics genes=baby.GetComponent<CreatureGenetics>();
        if(genes!=null)
        {
            if(parentA!=null && parentB!=null)genes.InheritFrom(parentA,parentB);
            else genes.RollRandomGenes();
        }
        CreatureAI ai=baby.GetComponent<CreatureAI>();
        if(ai!=null && genes!=null)ai.ApplyGeneticModifiers(genes);
        Destroy(gameObject);
    }
}