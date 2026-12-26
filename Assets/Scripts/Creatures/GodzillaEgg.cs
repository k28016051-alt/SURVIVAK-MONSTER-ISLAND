using System.Collections;
using UnityEngine;
[DisallowMultipleComponent]
public class GodzillaEgg : MonoBehaviour
{
    [SerializeField] private GameObject godzillaHatchlingPrefab;
    [SerializeField, Min(10f)] private float incubationSeconds = 1800f;
    [SerializeField] private Transform hatchPoint;
    [SerializeField] private bool startIncubationOnStart;
    private bool incubating;
    public bool IsIncubating => incubating;
    public float IncubationSeconds => incubationSeconds;
    private void Start() { if (startIncubationOnStart) BeginIncubation(); }
    public bool BeginIncubation()
    {
        if (incubating || godzillaHatchlingPrefab == null) return false;
        incubating = true;
        StartCoroutine(HatchRoutine());
        return true;
    }
    private IEnumerator HatchRoutine()
    {
        yield return new WaitForSeconds(incubationSeconds);
        Transform point = hatchPoint != null ? hatchPoint : transform;
        GameObject baby = Instantiate(godzillaHatchlingPrefab, point.position, point.rotation);
        baby.name = "Godzilla_Hatchling";
        CreatureAI ai = baby.GetComponent<CreatureAI>();
        if (ai != null) ai.enabled = false;
        DinosaurTaming taming = baby.GetComponent<DinosaurTaming>();
        if (taming != null) taming.enabled = false;
        Debug.Log("SURVIVAK: вылупился детёныш Годзиллы!");
        Destroy(gameObject);
    }
}