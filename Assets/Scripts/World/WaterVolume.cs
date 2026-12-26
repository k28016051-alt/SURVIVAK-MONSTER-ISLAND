using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class WaterVolume : MonoBehaviour
{
    [Header("Параметры воды")]
    [SerializeField] private float surfaceHeight;
    [SerializeField, Min(0f)] private float entryTolerance = 0.35f;
    [SerializeField] private bool drawGizmo = true;

    private BoxCollider triggerCollider;

    public float SurfaceHeight => surfaceHeight;

    private void Awake()
    {
        triggerCollider = GetComponent<BoxCollider>();
        triggerCollider.isTrigger = true;
    }

    public void Configure(float waterSurfaceHeight, Vector3 volumeSize)
    {
        surfaceHeight = waterSurfaceHeight;
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null) box = gameObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = volumeSize;
        box.center = new Vector3(0f, -volumeSize.y * 0.5f, 0f);
    }

    private void OnTriggerStay(Collider other)
    {
        ThirdPersonPlayer player = other.GetComponentInParent<ThirdPersonPlayer>();
        if (player == null) return;

        bool submerged = player.transform.position.y < surfaceHeight + entryTolerance;
        player.SetSwimming(submerged);
    }

    private void OnTriggerExit(Collider other)
    {
        ThirdPersonPlayer player = other.GetComponentInParent<ThirdPersonPlayer>();
        if (player != null) player.SetSwimming(false);
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawGizmo) return;
        Gizmos.color = new Color(0.1f, 0.55f, 0.95f, 0.25f);
        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null)
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
        }
    }
}
