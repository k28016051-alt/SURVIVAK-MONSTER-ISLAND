using System.Collections;
using Unity.Netcode;
using UnityEngine;
[DisallowMultipleComponent]
public class GodzillaEgg : NetworkBehaviour
{
    [SerializeField] private GameObject godzillaHatchlingPrefab;
    [SerializeField, Min(10f)] private float incubationSeconds = 1800f;
    [SerializeField] private Transform hatchPoint;
    [SerializeField] private bool startIncubationOnStart;
    private bool incubating;
    private float localIncubationStartTime;
    private readonly NetworkVariable<bool> replicatedIncubating = new NetworkVariable<bool>(false,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<double> incubationEndTime = new NetworkVariable<double>(0d,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public bool IsIncubating => IsSpawned ? replicatedIncubating.Value : incubating;
    public float IncubationSeconds => incubationSeconds;
    public float IncubationProgress
    {
        get
        {
            if (!IsIncubating) return 0f;
            if (!IsSpawned) return Mathf.Clamp01((Time.time - localIncubationStartTime) / incubationSeconds);
            double now = NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.Time : Time.time;
            double start = incubationEndTime.Value - incubationSeconds;
            return Mathf.Clamp01((float)((now - start) / incubationSeconds));
        }
    }
    private void Start() { if (startIncubationOnStart && (!IsSpawned || IsServer)) BeginIncubation(); }
    public override void OnNetworkSpawn()
    {
        replicatedIncubating.OnValueChanged += OnIncubationChanged;
        if (IsServer && incubating) incubationEndTime.Value = NetworkManager.ServerTime.Time + incubationSeconds;
    }

    public override void OnNetworkDespawn()
    {
        replicatedIncubating.OnValueChanged -= OnIncubationChanged;
    }

    private void OnIncubationChanged(bool previous, bool current) { incubating = current; }

    public bool BeginIncubation()
    {
        if (IsSpawned && !IsServer) return false;
        if (IsIncubating || godzillaHatchlingPrefab == null) return false;
        incubating = true;
        localIncubationStartTime = Time.time;
        if (IsSpawned)
        {
            replicatedIncubating.Value = true;
            incubationEndTime.Value = NetworkManager.ServerTime.Time + incubationSeconds;
        }
        StartCoroutine(HatchRoutine());
        return true;
    }
    private IEnumerator HatchRoutine()
    {
        if (IsSpawned && !IsServer) yield break;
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