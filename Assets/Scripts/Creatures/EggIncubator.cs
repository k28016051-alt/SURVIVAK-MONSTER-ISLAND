using System.Collections;
using UnityEngine;

public class EggIncubator : MonoBehaviour
{
    [Header("Яйцо и вылупление")]
    [SerializeField] private InventoryItemData eggItem;
    [SerializeField] private GameObject hatchlingPrefab;
    [SerializeField,Min(1f)] private float hatchSeconds=300f;
    [SerializeField] private Transform hatchPoint;
    [SerializeField] private bool startAutomatically;
    private bool incubating;
    private float elapsed;

    public bool IsIncubating=>incubating;
    public float Progress=>incubating?Mathf.Clamp01(elapsed/hatchSeconds):0f;

    private void Start(){if(startAutomatically)BeginIncubation();}

    public bool PlaceEgg(ItemInventory inventory)
    {
        if(incubating || inventory==null || eggItem==null || hatchlingPrefab==null)return false;
        if(!inventory.RemoveItem(eggItem,1))return false;
        BeginIncubation();
        return true;
    }

    public bool BeginIncubation()
    {
        if(incubating || hatchlingPrefab==null)return false;
        incubating=true;
        elapsed=0;
        StartCoroutine(HatchRoutine());
        return true;
    }

    private IEnumerator HatchRoutine()
    {
        while(elapsed<hatchSeconds)
        {
            elapsed+=Time.deltaTime;
            yield return null;
        }
        Transform point=hatchPoint!=null?hatchPoint:transform;
        GameObject hatchling=Instantiate(hatchlingPrefab,point.position,point.rotation);
        CreatureGenetics genes=hatchling.GetComponent<CreatureGenetics>();
        if(genes!=null)genes.RollRandomGenes();
        CreatureAI creature=hatchling.GetComponent<CreatureAI>();
        if(creature!=null && genes!=null)creature.ApplyGeneticModifiers(genes);
        incubating=false;
        elapsed=0;
        Debug.Log("SURVIVAK: яйцо вылупилось!");
    }
}