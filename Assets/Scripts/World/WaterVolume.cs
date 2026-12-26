using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class WaterVolume : MonoBehaviour
{
    [Header("Параметры воды")]
    [SerializeField] private float surfaceHeight;
    [SerializeField, Min(0f)] private float entryTolerance = 0.35f;
    [SerializeField, Min(0.05f)] private float scanInterval = 0.15f;
    [SerializeField] private bool drawGizmo = true;

    private BoxCollider triggerCollider;
    private readonly HashSet<ThirdPersonPlayer> trackedPlayers = new HashSet<ThirdPersonPlayer>();
    private float scanTimer;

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

    private void Update()
    {
        scanTimer += Time.deltaTime;
        if (scanTimer < scanInterval) return;
        scanTimer = 0f;
        ScanPlayers();
    }

    private void ScanPlayers()
    {
        if (triggerCollider == null) triggerCollider = GetComponent<BoxCollider>();
        Vector3 center = transform.TransformPoint(triggerCollider.center);
        Vector3 halfExtents = Vector3.Scale(triggerCollider.size * 0.5f, transform.lossyScale);
        Collider[] overlaps = Physics.OverlapBox(center, halfExtents, transform.rotation,
            ~0, QueryTriggerInteraction.Collide);

        HashSet<ThirdPersonPlayer> currentPlayers = new HashSet<ThirdPersonPlayer>();
        foreach (Collider overlap in overlaps)
        {
            ThirdPersonPlayer player = overlap.GetComponentInParent<ThirdPersonPlayer>();
            if (player == null || player.transform.position.y >= surfaceHeight + entryTolerance)
                continue;

            currentPlayers.Add(player);
            player.SetSwimming(true);
        }

        foreach (ThirdPersonPlayer previous in trackedPlayers)
        {
            if (previous != null && !currentPlayers.Contains(previous))
                previous.SetSwimming(false);
        }

        trackedPlayers.Clear();
        foreach (ThirdPersonPlayer player in currentPlayers)
            trackedPlayers.Add(player);
    }

    private void OnDisable()
    {
        foreach (ThirdPersonPlayer player in trackedPlayers)
            if (player != null) player.SetSwimming(false);
        trackedPlayers.Clear();
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawGizmo) return;
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null) return;
        Gizmos.color = new Color(0.1f, 0.55f, 0.95f, 0.25f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(box.center, box.size);
    }
}
