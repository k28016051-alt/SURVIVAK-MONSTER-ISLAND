using Unity.Netcode;
using UnityEngine;

/// <summary>Серверное размещение и улучшение сетевых построек. Все prefab должны иметь NetworkObject.</summary>
[RequireComponent(typeof(NetworkObject))]
public class NetworkBuildCommand : NetworkBehaviour
{
    [SerializeField] private GameObject[] foundationPrefabs = new GameObject[4];
    [SerializeField] private GameObject[] ceilingPrefabs = new GameObject[4];
    [SerializeField] private GameObject[] halfWallPrefabs = new GameObject[4];
    [SerializeField] private GameObject[] roofPrefabs = new GameObject[4];
    [SerializeField] private GameObject[] wallPrefabs = new GameObject[4];
    [SerializeField] private GameObject[] stairsPrefabs = new GameObject[4];
    [SerializeField, Min(1f)] private float maxBuildDistance = 7f;
    [SerializeField, Min(0.1f)] private float buildCooldown = 0.35f;
    private float nextBuildTime;

    public void RequestPlace(BuildableStructure.PieceType piece, BuildableStructure.MaterialTier tier, Vector3 position, Quaternion rotation)
    {
        if (IsOwner && IsSpawned)
            PlaceServerRpc((int)piece, (int)tier, position, rotation);
    }

    public void RequestUpgrade(NetworkObjectReference target)
    {
        if (IsOwner && IsSpawned) UpgradeServerRpc(target);
    }

    [ServerRpc]
    private void PlaceServerRpc(int pieceValue, int tierValue, Vector3 position, Quaternion rotation)
    {
        NetworkPlayerAuthority authority = GetComponent<NetworkPlayerAuthority>();
        if (!IsServer || authority == null || authority.Health.Value <= 0f || Time.time < nextBuildTime ||
            pieceValue < 0 || pieceValue > 5 || tierValue < 0 || tierValue > 3) return;
        if (Vector3.Distance(transform.position, position) > maxBuildDistance ||
            float.IsNaN(position.x) || float.IsNaN(position.y) || float.IsNaN(position.z)) return;
        nextBuildTime = Time.time + buildCooldown;
        GameObject prefab = GetPrefab((BuildableStructure.PieceType)pieceValue, (BuildableStructure.MaterialTier)tierValue);
        if (prefab == null || !prefab.TryGetComponent<NetworkObject>(out _)) return;
        Inventory inventory = GetComponent<Inventory>();
        ResourceNode.ResourceType costType;
        switch ((BuildableStructure.MaterialTier)tierValue)
        {
            case BuildableStructure.MaterialTier.Wood: costType = ResourceNode.ResourceType.Wood; break;
            case BuildableStructure.MaterialTier.Stone: costType = ResourceNode.ResourceType.Stone; break;
            case BuildableStructure.MaterialTier.Metal: costType = ResourceNode.ResourceType.Metal; break;
            default: costType = ResourceNode.ResourceType.HighQualityMetal; break;
        }
        if (inventory == null || !inventory.Spend(costType, 10)) return;
        TerritoryCupboard[] cupboards = FindObjectsByType<TerritoryCupboard>(FindObjectsSortMode.None);
        PvPPlayerIdentity builderIdentity = GetComponent<PvPPlayerIdentity>();
        string builderId = builderIdentity != null ? builderIdentity.PlayerId : OwnerClientId.ToString();
        foreach (TerritoryCupboard cupboard in cupboards)
            if (cupboard != null && !cupboard.IsBuildAllowed(position, builderId))
            { inventory.Add(costType, 10); return; }

        GameObject placed = Instantiate(prefab, position, rotation);
        BuildableStructure marker = placed.GetComponent<BuildableStructure>();
        if (marker == null) marker = placed.AddComponent<BuildableStructure>();
        marker.SetData((BuildableStructure.PieceType)pieceValue, (BuildableStructure.MaterialTier)tierValue);
        BuildingSaveIdentity identity = placed.GetComponent<BuildingSaveIdentity>();
        if (identity == null) identity = placed.AddComponent<BuildingSaveIdentity>();
        identity.Configure(prefab.name, System.Guid.NewGuid().ToString("N"));
        TerritoryCupboard placedCupboard = placed.GetComponentInChildren<TerritoryCupboard>(true);
        if (placedCupboard != null) placedCupboard.ConfigureOwner(builderId);
        placed.GetComponent<NetworkObject>().Spawn(true);
    }

    [ServerRpc]
    private void UpgradeServerRpc(NetworkObjectReference targetReference)
    {
        NetworkPlayerAuthority authority = GetComponent<NetworkPlayerAuthority>();
        if (!IsServer || authority == null || authority.Health.Value <= 0f || Time.time < nextBuildTime ||
            !targetReference.TryGet(out NetworkObject target) || target == null || !target.IsSpawned ||
            Vector3.Distance(transform.position, target.transform.position) > maxBuildDistance) return;
        nextBuildTime = Time.time + buildCooldown;
        BuildableStructure old = target.GetComponent<BuildableStructure>();
        if (old == null) return;
        string playerId = GetComponent<PvPPlayerIdentity>() != null ? GetComponent<PvPPlayerIdentity>().PlayerId : OwnerClientId.ToString();
        foreach (TerritoryCupboard cupboard in FindObjectsByType<TerritoryCupboard>(FindObjectsSortMode.None))
            if (cupboard != null && !cupboard.IsBuildAllowed(old.transform.position, playerId)) return;
        BuildableStructure.MaterialTier next;
        ResourceNode.ResourceType costType;
        int cost;
        switch (old.Tier)
        {
            case BuildableStructure.MaterialTier.Wood: next = BuildableStructure.MaterialTier.Stone; costType = ResourceNode.ResourceType.Stone; cost = 20; break;
            case BuildableStructure.MaterialTier.Stone: next = BuildableStructure.MaterialTier.Metal; costType = ResourceNode.ResourceType.Metal; cost = 25; break;
            case BuildableStructure.MaterialTier.Metal: next = BuildableStructure.MaterialTier.HighQualityMetal; costType = ResourceNode.ResourceType.HighQualityMetal; cost = 20; break;
            default: return;
        }
        GameObject prefab = GetPrefab(old.Type, next);
        Inventory inventory = GetComponent<Inventory>();
        if (prefab == null || !prefab.TryGetComponent<NetworkObject>(out _) || inventory == null || !inventory.Spend(costType, cost)) return;
        Vector3 pos = old.transform.position; Quaternion rot = old.transform.rotation;
        BuildingSaveIdentity oldId = old.GetComponent<BuildingSaveIdentity>();
        string id = oldId != null ? oldId.PersistentId : System.Guid.NewGuid().ToString("N");
        GameObject upgraded = Instantiate(prefab, pos, rot);
        BuildableStructure marker = upgraded.GetComponent<BuildableStructure>();
        if (marker == null) marker = upgraded.AddComponent<BuildableStructure>();
        marker.SetData(old.Type, next);
        BuildingSaveIdentity identity = upgraded.GetComponent<BuildingSaveIdentity>();
        if (identity == null) identity = upgraded.AddComponent<BuildingSaveIdentity>();
        identity.Configure(prefab.name, id);
        upgraded.GetComponent<NetworkObject>().Spawn(true);
        target.Despawn(true);
    }

    private GameObject GetPrefab(BuildableStructure.PieceType piece, BuildableStructure.MaterialTier tier)
    {
        GameObject[] variants = piece == BuildableStructure.PieceType.Foundation ? foundationPrefabs :
            piece == BuildableStructure.PieceType.Ceiling ? ceilingPrefabs :
            piece == BuildableStructure.PieceType.HalfWall ? halfWallPrefabs :
            piece == BuildableStructure.PieceType.Roof ? roofPrefabs :
            piece == BuildableStructure.PieceType.Wall ? wallPrefabs : stairsPrefabs;
        int index = (int)tier;
        return variants != null && index >= 0 && index < variants.Length ? variants[index] : null;
    }
}
