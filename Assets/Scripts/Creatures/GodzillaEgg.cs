using System.Collections;
using Unity.Netcode;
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
        NetworkObject eggNetworkObject = GetComponent<NetworkObject>();
        if (eggNetworkObject != null && eggNetworkObject.IsSpawned &&
            (eggNetworkObject.NetworkManager == null || !eggNetworkObject.NetworkManager.IsServer)) return false;
        if (incubating || godzillaHatchlingPrefab == null) return false;
        incubating = true;
        StartCoroutine(HatchRoutine());
        return true;
    }
    private IEnumerator HatchRoutine()
    {
        yield return new WaitForSeconds(incubationSeconds);
        Transform point = hatchPoint != null ? hatchPoint : transform;
        NetworkObject eggNetworkObject = GetComponent<NetworkObject>();
        bool networked = eggNetworkObject != null && eggNetworkObject.IsSpawned;
        GameObject baby = Instantiate(godzillaHatchlingPrefab, point.position, point.rotation);
        baby.name = "Godzilla_Hatchling";
        if (networked)
        {
            NetworkObject babyNetworkObject = baby.GetComponent<NetworkObject>();
            if (babyNetworkObject == null)
            {
                Debug.LogError("SURVIVAK: сетевой детёныш Годзиллы должен иметь NetworkObject.");
                Destroy(baby);
                yield break;
            }
            babyNetworkObject.Spawn(true);
            eggNetworkObject.Despawn(true);
        }
        else Destroy(gameObject);
        Debug.Log("SURVIVAK: вылупился детёныш Годзиллы!");
    }
}