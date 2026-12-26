using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CreatureSpawnZone : MonoBehaviour
{
    public enum Biome { Jungle, Highlands, Coast, Cave }

    [System.Serializable]
    public class SpawnEntry
    {
        public GameObject prefab;
        [Min(0.01f)] public float weight = 1f;
    }

    [Header("Зона обитания")]
    [SerializeField] private Biome biome = Biome.Jungle;
    [SerializeField, Min(5f)] private float spawnRadius = 28f;
    [SerializeField, Min(1)] private int maxAlive = 5;
    [SerializeField, Min(1f)] private float respawnInterval = 35f;
    [SerializeField, Min(0f)] private float minimumPlayerDistance = 18f;
    [SerializeField] private LayerMask groundMask = ~0;

    [Header("Существа этой зоны")]
    [SerializeField] private List<SpawnEntry> creatures = new List<SpawnEntry>();

    private readonly List<GameObject> alive = new List<GameObject>();
    private Coroutine spawnRoutine;

    public Biome ZoneBiome => biome;
    public int AliveCount
    {
        get
        {
            alive.RemoveAll(item => item == null);
            return alive.Count;
        }
    }

    public void Configure(Biome zoneBiome, float radius, int population, float respawnSeconds)
    {
        biome = zoneBiome;
        spawnRadius = Mathf.Max(5f, radius);
        maxAlive = Mathf.Max(1, population);
        respawnInterval = Mathf.Max(1f, respawnSeconds);
    }

    private void OnEnable()
    {
        spawnRoutine = StartCoroutine(SpawnLoop());
    }

    private void OnDisable()
    {
        if (spawnRoutine != null) StopCoroutine(spawnRoutine);
    }

    private IEnumerator SpawnLoop()
    {
        Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
        if (manager != null && manager.IsListening && !manager.IsServer) yield break;
        yield return new WaitForSeconds(2f);
        bool networkModeEntered = false;
        while (true)
        {
            Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
            if (manager != null && manager.IsListening)
            {
                if (!networkModeEntered)
                {
                    foreach (GameObject oldCreature in alive)
                        if (oldCreature != null && oldCreature.GetComponent<Unity.Netcode.NetworkObject>() != null &&
                            !oldCreature.GetComponent<Unity.Netcode.NetworkObject>().IsSpawned) Destroy(oldCreature);
                    alive.Clear();
                    networkModeEntered = true;
                }
                if (!manager.IsServer) yield break;
            }
            alive.RemoveAll(item => item == null);
            while (alive.Count < maxAlive)
            {
                if (!TrySpawnOne()) break;
                yield return new WaitForSeconds(0.35f);
            }
            yield return new WaitForSeconds(respawnInterval);
        }
    }

    private bool TrySpawnOne()
    {
        GameObject prefab = ChoosePrefab();
        if (prefab == null) return false;

        for (int attempt = 0; attempt < 12; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle * spawnRadius;
            Vector3 origin = transform.position + new Vector3(offset.x, 35f, offset.y);
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 70f, groundMask, QueryTriggerInteraction.Ignore))
                continue;
            if (hit.normal.y < 0.65f) continue;
            if (minimumPlayerDistance > 0f && IsPlayerTooClose(hit.point)) continue;

            GameObject creature = Instantiate(prefab, hit.point, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            creature.name = prefab.name + "_" + biome + "_Wild";
            Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
            if (manager != null && manager.IsListening)
            {
                Unity.Netcode.NetworkObject networkObject = creature.GetComponent<Unity.Netcode.NetworkObject>();
                if (!manager.IsServer || networkObject == null)
                {
                    Debug.LogError("SURVIVAK: сетевая зона существ требует зарегистрированный prefab с NetworkObject: " + prefab.name);
                    Destroy(creature);
                    return false;
                }
                networkObject.Spawn(true);
            }
            alive.Add(creature);
            return true;
        }
        return false;
    }

    private GameObject ChoosePrefab()
    {
        float totalWeight = 0f;
        foreach (SpawnEntry entry in creatures)
            if (entry != null && entry.prefab != null)
                totalWeight += Mathf.Max(0.01f, entry.weight);
        if (totalWeight <= 0f) return null;

        float roll = Random.value * totalWeight;
        foreach (SpawnEntry entry in creatures)
        {
            if (entry == null || entry.prefab == null) continue;
            roll -= Mathf.Max(0.01f, entry.weight);
            if (roll <= 0f) return entry.prefab;
        }
        return null;
    }

    private bool IsPlayerTooClose(Vector3 position)
    {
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
        Gizmos.color = biome == Biome.Cave ? new Color(0.55f, 0.4f, 0.8f) :
            biome == Biome.Coast ? new Color(0.2f, 0.75f, 0.9f) :
            biome == Biome.Highlands ? new Color(0.8f, 0.65f, 0.25f) :
            new Color(0.2f, 0.8f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, spawnRadius);
    }
}
