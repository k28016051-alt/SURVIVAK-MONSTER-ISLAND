using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Спавнит заданные подводные префабы в заданном радиусе и диапазоне глубин.</summary>
public class UnderwaterCreatureSpawnZone : MonoBehaviour
{
    [System.Serializable]
    public class SpawnEntry
    {
        public GameObject prefab;
        [Min(0.01f)] public float weight = 1f;
    }

    [Header("Зона")]
    [SerializeField, Min(2f)] private float spawnRadius = 35f;
    [SerializeField, Min(1)] private int maxAlive = 5;
    [SerializeField, Min(1f)] private float respawnInterval = 45f;
    [SerializeField, Min(0.2f)] private float minimumDepth = 3f;
    [SerializeField, Min(0.2f)] private float maximumDepth = 24f;
    [SerializeField] private float waterSurfaceHeight;
    [SerializeField] private List<SpawnEntry> creatures = new List<SpawnEntry>();

    private readonly List<GameObject> alive = new List<GameObject>();
    private Coroutine routine;

    public void Configure(float surfaceHeight, float radius, int population, float minDepth, float maxDepth, float respawnSeconds = -1f)
    {
        waterSurfaceHeight = surfaceHeight;
        spawnRadius = Mathf.Max(2f, radius);
        maxAlive = Mathf.Max(1, population);
        minimumDepth = Mathf.Max(0.2f, minDepth);
        maximumDepth = Mathf.Max(minimumDepth + 0.2f, maxDepth);
        if (respawnSeconds > 0f) respawnInterval = respawnSeconds;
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
        yield return new WaitForSeconds(2f);
        bool networkModeEntered = false;
        while (true)
        {
            manager = Unity.Netcode.NetworkManager.Singleton;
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
                if (!TrySpawn()) break;
                yield return new WaitForSeconds(0.4f);
            }
            yield return new WaitForSeconds(respawnInterval);
        }
    }

    private bool TrySpawn()
    {
        GameObject prefab = ChoosePrefab();
        if (prefab == null) return false;

        Vector2 offset = Random.insideUnitCircle * spawnRadius;
        float depth = Random.Range(minimumDepth, maximumDepth);
        Vector3 position = transform.position + new Vector3(offset.x, 0f, offset.y);
        position.y = waterSurfaceHeight - depth;

        GameObject creature = Instantiate(prefab, position,
            Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        creature.name = prefab.name + "_Underwater_Wild";

        Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
        if (manager != null && manager.IsListening)
        {
            Unity.Netcode.NetworkObject networkObject = creature.GetComponent<Unity.Netcode.NetworkObject>();
            if (!manager.IsServer || networkObject == null)
            {
                Debug.LogError("SURVIVAK: подводная сетевая зона требует зарегистрированный prefab с NetworkObject: " + prefab.name);
                Destroy(creature);
                return false;
            }
            networkObject.Spawn(true);
        }

        UnderwaterCreatureController controller = creature.GetComponent<UnderwaterCreatureController>();
        if (controller != null)
            controller.ConfigureWater(waterSurfaceHeight, minimumDepth, maximumDepth);
        else
            Debug.LogWarning("Подводный префаб должен иметь UnderwaterCreatureController: " + prefab.name);

        alive.Add(creature);
        return true;
    }

    private GameObject ChoosePrefab()
    {
        float total = 0f;
        foreach (SpawnEntry entry in creatures)
            if (entry != null && entry.prefab != null)
                total += Mathf.Max(0.01f, entry.weight);
        if (total <= 0f) return null;

        float roll = Random.value * total;
        foreach (SpawnEntry entry in creatures)
        {
            if (entry == null || entry.prefab == null) continue;
            roll -= Mathf.Max(0.01f, entry.weight);
            if (roll <= 0f) return entry.prefab;
        }
        return null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.05f, 0.65f, 0.95f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, spawnRadius);
    }
}
