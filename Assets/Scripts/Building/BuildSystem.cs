using System;
using UnityEngine;

public class BuildSystem : MonoBehaviour
{
    [Header("Камера и инвентарь")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Inventory inventory;
    [Header("Защита территории")]
    [SerializeField] private string builderId = "local_player";

    [Header("Фундаменты: дерево, камень, металл, металл высокого качества")]
    [SerializeField] private GameObject[] foundationPrefabs = new GameObject[4];
    [Header("Потолки")]
    [SerializeField] private GameObject[] ceilingPrefabs = new GameObject[4];
    [Header("Полустены")]
    [SerializeField] private GameObject[] halfWallPrefabs = new GameObject[4];
    [Header("Крыши")]
    [SerializeField] private GameObject[] roofPrefabs = new GameObject[4];
    [Header("Стены")]
    [SerializeField] private GameObject[] wallPrefabs = new GameObject[4];
    [Header("Лестницы")]
    [SerializeField] private GameObject[] stairsPrefabs = new GameObject[4];

    [Header("Размещение")]
    [SerializeField] private float placeDistance = 5f;
    [SerializeField] private float gridSize = 1f;
    [SerializeField] private LayerMask placementMask = ~0;
    [SerializeField] private float rotationStep = 90f;

    [Header("Улучшение построек")]
    [SerializeField] private float upgradeDistance = 5f;
    [SerializeField] private int woodToStoneCost = 20;
    [SerializeField] private int stoneToMetalCost = 25;
    [SerializeField] private int metalToHighQualityCost = 20;

    private BuildableStructure.PieceType selectedPiece = BuildableStructure.PieceType.Foundation;
    private BuildableStructure.MaterialTier selectedTier = BuildableStructure.MaterialTier.Wood;
    private float rotationY;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        if (inventory == null) inventory = GetComponent<Inventory>();
    }

    public void SelectFoundation() { selectedPiece = BuildableStructure.PieceType.Foundation; }
    public void SelectCeiling() { selectedPiece = BuildableStructure.PieceType.Ceiling; }
    public void SelectHalfWall() { selectedPiece = BuildableStructure.PieceType.HalfWall; }
    public void SelectRoof() { selectedPiece = BuildableStructure.PieceType.Roof; }
    public void SelectWall() { selectedPiece = BuildableStructure.PieceType.Wall; }
    public void SelectStairs() { selectedPiece = BuildableStructure.PieceType.Stairs; }

    public void SelectWood() { selectedTier = BuildableStructure.MaterialTier.Wood; }
    public void SelectStone() { selectedTier = BuildableStructure.MaterialTier.Stone; }
    public void SelectMetal() { selectedTier = BuildableStructure.MaterialTier.Metal; }
    public void SelectHighQualityMetal() { selectedTier = BuildableStructure.MaterialTier.HighQualityMetal; }

    public void RotatePiece()
    {
        rotationY = (rotationY + rotationStep) % 360f;
    }

    public void PlaceSelectedPiece()
    {
        if (playerCamera == null)
        {
            Debug.LogWarning("Строительство: не назначена камера игрока.");
            return;
        }

        GameObject prefab = GetPrefab(selectedPiece, selectedTier);
        if (prefab == null)
        {
            Debug.LogWarning($"Не назначена модель: {selectedPiece}, материал {selectedTier}.");
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, placeDistance, placementMask))
            return;

        Vector3 position = hit.point;
        if (gridSize > 0f)
        {
            position.x = Mathf.Round(position.x / gridSize) * gridSize;
            position.y = Mathf.Round(position.y / gridSize) * gridSize;
            position.z = Mathf.Round(position.z / gridSize) * gridSize;
        }

        NetworkBuildCommand networkBuild = GetComponent<NetworkBuildCommand>();
        Unity.Netcode.NetworkObject playerNetworkObject = GetComponent<Unity.Netcode.NetworkObject>();
        if (networkBuild != null && playerNetworkObject != null && playerNetworkObject.IsSpawned)
        {
            networkBuild.RequestPlace(selectedPiece, selectedTier, position, Quaternion.Euler(0f, rotationY, 0f));
            return;
        }

        TerritoryCupboard[] cupboards = FindObjectsByType<TerritoryCupboard>(FindObjectsSortMode.None);
        foreach (TerritoryCupboard cupboard in cupboards)
        {
            if (cupboard != null && !cupboard.IsBuildAllowed(position, builderId))
            {
                Debug.Log("Строительство запрещено: территория защищена чужим шкафом.");
                return;
            }
        }

        if (!TryPayPlacementCost(selectedTier))
            return;

        GameObject placed = Instantiate(prefab, position, Quaternion.Euler(0f, rotationY, 0f));
        BuildableStructure marker = placed.GetComponent<BuildableStructure>();
        if (marker == null) marker = placed.AddComponent<BuildableStructure>();
        marker.SetData(selectedPiece, selectedTier);
        BuildingSaveIdentity saveIdentity = placed.GetComponent<BuildingSaveIdentity>();
        if (saveIdentity == null) saveIdentity = placed.AddComponent<BuildingSaveIdentity>();
        saveIdentity.Configure(prefab.name, Guid.NewGuid().ToString("N"));
    }

    // Назначь этот метод кнопке «Улучшить».
    public void UpgradeTarget()
    {
        if (playerCamera == null || inventory == null)
        {
            Debug.LogWarning("Для улучшения назначь камеру и инвентарь.");
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, upgradeDistance))
            return;

        BuildableStructure structure = hit.collider.GetComponentInParent<BuildableStructure>();
        if (structure == null)
        {
            Debug.Log("Наведи прицел на свою постройку.");
            return;
        }

        Unity.Netcode.NetworkObject playerNetworkObject = GetComponent<Unity.Netcode.NetworkObject>();
        Unity.Netcode.NetworkObject targetNetworkObject = structure.GetComponent<Unity.Netcode.NetworkObject>();
        NetworkBuildCommand networkBuild = GetComponent<NetworkBuildCommand>();
        if (networkBuild != null && playerNetworkObject != null && playerNetworkObject.IsSpawned)
        {
            if (targetNetworkObject != null && targetNetworkObject.IsSpawned)
                networkBuild.RequestUpgrade(new Unity.Netcode.NetworkObjectReference(targetNetworkObject));
            return;
        }

        TerritoryCupboard[] cupboards = FindObjectsByType<TerritoryCupboard>(FindObjectsSortMode.None);
        foreach (TerritoryCupboard cupboard in cupboards)
        {
            if (cupboard != null && !cupboard.IsBuildAllowed(structure.transform.position, builderId))
            {
                Debug.Log("Нельзя улучшать постройку на чужой территории.");
                return;
            }
        }

        BuildableStructure.MaterialTier nextTier;
        ResourceNode.ResourceType costType;
        int cost;

        switch (structure.Tier)
        {
            case BuildableStructure.MaterialTier.Wood:
                nextTier = BuildableStructure.MaterialTier.Stone;
                costType = ResourceNode.ResourceType.Stone;
                cost = woodToStoneCost;
                break;
            case BuildableStructure.MaterialTier.Stone:
                nextTier = BuildableStructure.MaterialTier.Metal;
                costType = ResourceNode.ResourceType.Metal;
                cost = stoneToMetalCost;
                break;
            case BuildableStructure.MaterialTier.Metal:
                nextTier = BuildableStructure.MaterialTier.HighQualityMetal;
                costType = ResourceNode.ResourceType.HighQualityMetal;
                cost = metalToHighQualityCost;
                break;
            default:
                Debug.Log("Это строение уже улучшено до максимального уровня.");
                return;
        }

        GameObject nextPrefab = GetPrefab(structure.Type, nextTier);
        if (nextPrefab == null)
        {
            Debug.LogWarning($"Не назначена модель улучшения: {structure.Type}, {nextTier}.");
            return;
        }

        if (!inventory.Has(costType, cost))
        {
            Debug.Log($"Не хватает ресурса для улучшения: нужно {cost} ед. ресурса {costType}.");
            return;
        }

        Transform oldTransform = structure.transform;
        Vector3 position = oldTransform.position;
        Quaternion rotation = oldTransform.rotation;
        Transform parent = oldTransform.parent;

        if (!inventory.Spend(costType, cost))
            return;

        GameObject upgraded = Instantiate(nextPrefab, position, rotation, parent);
        BuildableStructure upgradedMarker = upgraded.GetComponent<BuildableStructure>();
        if (upgradedMarker == null) upgradedMarker = upgraded.AddComponent<BuildableStructure>();
        upgradedMarker.SetData(structure.Type, nextTier);
        BuildingSaveIdentity oldIdentity = structure.GetComponent<BuildingSaveIdentity>();
        string persistentId = oldIdentity != null ? oldIdentity.PersistentId : Guid.NewGuid().ToString("N");
        BuildingSaveIdentity upgradedIdentity = upgraded.GetComponent<BuildingSaveIdentity>();
        if (upgradedIdentity == null) upgradedIdentity = upgraded.AddComponent<BuildingSaveIdentity>();
        upgradedIdentity.Configure(nextPrefab.name, persistentId);
        Destroy(structure.gameObject);
    }

    private bool TryPayPlacementCost(BuildableStructure.MaterialTier tier)
    {
        if (inventory == null)
        {
            Debug.LogWarning("Для строительства назначь инвентарь игрока.");
            return false;
        }

        ResourceNode.ResourceType resource;
        int amount = 10;

        switch (tier)
        {
            case BuildableStructure.MaterialTier.Wood:
                resource = ResourceNode.ResourceType.Wood;
                break;
            case BuildableStructure.MaterialTier.Stone:
                resource = ResourceNode.ResourceType.Stone;
                break;
            case BuildableStructure.MaterialTier.Metal:
                resource = ResourceNode.ResourceType.Metal;
                break;
            case BuildableStructure.MaterialTier.HighQualityMetal:
                resource = ResourceNode.ResourceType.HighQualityMetal;
                break;
            default:
                return false;
        }

        if (!inventory.Spend(resource, amount))
        {
            Debug.Log($"Не хватает материала {resource}: для установки нужно {amount}.");
            return false;
        }

        return true;
    }

    private GameObject GetPrefab(BuildableStructure.PieceType piece, BuildableStructure.MaterialTier tier)
    {
        GameObject[] variants = null;

        switch (piece)
        {
            case BuildableStructure.PieceType.Foundation: variants = foundationPrefabs; break;
            case BuildableStructure.PieceType.Ceiling: variants = ceilingPrefabs; break;
            case BuildableStructure.PieceType.HalfWall: variants = halfWallPrefabs; break;
            case BuildableStructure.PieceType.Roof: variants = roofPrefabs; break;
            case BuildableStructure.PieceType.Wall: variants = wallPrefabs; break;
            case BuildableStructure.PieceType.Stairs: variants = stairsPrefabs; break;
        }

        int index = (int)tier;
        if (variants == null || index < 0 || index >= variants.Length)
            return null;

        return variants[index];
    }
}
