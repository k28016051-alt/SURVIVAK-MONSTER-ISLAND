using System.Collections;
using UnityEngine;

/// <summary>
/// Локальная зона появления одного босса. Поддерживает наземную и подводную точку.
/// Для настоящего онлайна спавн должен выполняться сервером.
/// </summary>
[DisallowMultipleComponent]
public class BossSpawnZone : MonoBehaviour
{
    [Header("Босс")]
    [SerializeField] private GameObject bossPrefab;
    [SerializeField, Min(1f)] private float respawnSeconds = 300f;
    [SerializeField, Min(0f)] private float minimumPlayerDistance = 35f;
    [SerializeField] private bool spawnUnderwater;

    [Header("Параметры точки появления")]
    [SerializeField, Min(2f)] private float spawnRadius = 12f;
    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField] private float waterSurfaceHeight;
    [SerializeField, Min(0.2f)] private float minimumDepth = 16f;
    [SerializeField, Min(0.2f)] private float maximumDepth = 23f;

    private GameObject activeBoss;
    private Coroutine routine;

    public void Configure(GameObject prefab, bool underwater, float cooldown, float radius)
    {
        bossPrefab = prefab;
        spawnUnderwater = underwater;
        respawnSeconds = Mathf.Max(1f, cooldown);
        spawnRadius = Mathf.Max(2f, radius);
    }

    public void ConfigureWater(float surfaceHeight, float minDepth, float maxDepth)
    {
        waterSurfaceHeight = surfaceHeight;
        minimumDepth = Mathf.Max(0.2f, minDepth);
        maximumDepth = Mathf.Max(minimumDepth + 0.2f, maxDepth);
        spawnUnderwater = true;
    }

    private void OnEnable()
    {
        routine = StartCoroutine(SpawnLoop());
    }

    private void OnDisable()
    {
        if (routine != null) StopCoroutine(routine);
    }

    private IEnumerator SpawnLoop()
    {
        Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
        if (manager != null && manager.IsListening && !manager.IsServer) yield break;
        yield return new WaitForSeconds(3f);
        bool networkModeEntered = false;
        while (true)
        {
            Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
            if (manager != null && manager.IsListening)
            {
                if (!networkModeEntered)
                {
                    if (activeBoss != null)
                    {
                        Unity.Netcode.NetworkObject oldBoss = activeBoss.GetComponent<Unity.Netcode.NetworkObject>();
                        if (oldBoss == null || !oldBoss.IsSpawned) Destroy(activeBoss);
                    }
                    activeBoss = null;
                    networkModeEntered = true;
                }
                if (!manager.IsServer) yield break;
            }
            if (IsBossGone())
            {
                activeBoss = null;
                if (bossPrefab != null && !IsPlayerTooClose())
                    TrySpawnBoss();
            }
            yield return new WaitForSeconds(respawnSeconds);
        }
    }

    private bool IsBossGone()
    {
        if (activeBoss == null) return true;
        CreatureAI ai = activeBoss.GetComponent<CreatureAI>();
        return ai != null && ai.IsDead;
    }

    private bool TrySpawnBoss()
    {
        if (bossPrefab == null) return false;

        Vector3 spawnPosition;
        if (spawnUnderwater)
        {
            Vector2 offset = Random.insideUnitCircle * spawnRadius;
            float depth = Random.Range(minimumDepth, maximumDepth);
            spawnPosition = transform.position + new Vector3(offset.x, 0f, offset.y);
            spawnPosition.y = waterSurfaceHeight - depth;
        }
        else
        {
            if (!TryFindGround(out spawnPosition)) return false;
        }

        if (IsPlayerTooClose(spawnPosition)) return false;

        activeBoss = Instantiate(
            bossPrefab,
            spawnPosition,
            Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));

        activeBoss.name = bossPrefab.name + "_Boss";
        Unity.Netcode.NetworkObject bossNetworkObject = activeBoss.GetComponent<Unity.Netcode.NetworkObject>();
        Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
        if (manager != null && manager.IsListening)
        {
            if (!manager.IsServer || bossNetworkObject == null)
            {
                Debug.LogError("SURVIVAK: сетевая зона босса требует NetworkObject на prefab и серверный спавн.");
                Destroy(activeBoss);
                activeBoss = null;
                return false;
            }
            bossNetworkObject.Spawn(true);
        }
        if (spawnUnderwater)
        {
            UnderwaterCreatureController underwater = activeBoss.GetComponent<UnderwaterCreatureController>();
            if (underwater != null)
                underwater.ConfigureWater(waterSurfaceHeight, minimumDepth, maximumDepth);
        }

        if (activeBoss.GetComponent<CreatureAI>() == null)
            Debug.LogWarning("SURVIVAK: для автоматического контроля смерти боссу нужен CreatureAI: " + bossPrefab.name);

        return true;
    }

    private bool TryFindGround(out Vector3 position)
    {
        for (int attempt = 0; attempt < 16; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle * spawnRadius;
            Vector3 origin = transform.position + new Vector3(offset.x, 45f, offset.y);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 100f, groundMask, QueryTriggerInteraction.Ignore) &&
                hit.normal.y >= 0.65f)
            {
                position = hit.point;
                return true;
            }
        }

        position = transform.position;
        return false;
    }

    private bool IsPlayerTooClose()
    {
        return IsPlayerTooClose(transform.position);
    }

    private bool IsPlayerTooClose(Vector3 position)
    {
        if (minimumPlayerDistance <= 0f) return false;
        Health[] players = FindObjectsByType<Health>(FindObjectsSortMode.None);
        foreach (Health player in players)
        {
            if (player == null || player.IsDead) continue;
            if (Vector3.Distance(position, player.transform.position) < minimumPlayerDistance)
                return true;
        }
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.9f, 0.12f, 0.12f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, spawnRadius);
    }
}
