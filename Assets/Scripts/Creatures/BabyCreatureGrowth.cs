using UnityEngine;

public class BabyCreatureGrowth : MonoBehaviour
{
    [Header("Рост детёныша")]
    [SerializeField,Min(1f)] private float growSeconds=900f;
    [SerializeField,Min(.05f)] private float babyScale=.35f;
    [SerializeField,Min(.1f)] private float adultScale=1f;
    [SerializeField] private InventoryItemData food;
    [SerializeField,Min(1)] private int foodPerFeeding=1;
    [SerializeField] private bool requireFeeding=true;
    [SerializeField] private bool startAsBaby=true;

    private float growth;
    private bool adult;
    private Vector3 originalScale;

    public float GrowthPercent=>Mathf.Clamp01(growth/growSeconds);
    public bool IsAdult=>adult;

    private void Awake()
    {
        originalScale=transform.localScale;
        if(startAsBaby)transform.localScale=originalScale*babyScale;
        else {growth=growSeconds;adult=true;}
    }

    public bool Feed(ItemInventory inventory)
    {
        if(adult || inventory==null || food==null || !inventory.RemoveItem(food,foodPerFeeding))return false;
        growth=Mathf.Min(growSeconds,growth+growSeconds*.08f);
        UpdateGrowth();
        return true;
    }

    private void Update()
    {
        if(adult)return;
        if(!requireFeeding)growth=Mathf.Min(growSeconds,growth+Time.deltaTime);
        UpdateGrowth();
    }

    private void UpdateGrowth()
    {
        float t=Mathf.Clamp01(growth/growSeconds);
        transform.localScale=originalScale*Mathf.Lerp(babyScale,adultScale,t);
        if(t>=1f && !adult)
        {
            adult=true;
            Debug.Log("SURVIVAK: детёныш вырос — "+name);
        }
    }
}