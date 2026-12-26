using UnityEngine;

public class BuildSystem : MonoBehaviour
{
    public enum BuildPiece
    {
        Foundation,
        Ceiling,
        HalfWall,
        Roof,
        Wall,
        Stairs
    }

    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform player;
    [SerializeField] private GameObject foundationPrefab;
    [SerializeField] private GameObject ceilingPrefab;
    [SerializeField] private GameObject halfWallPrefab;
    [SerializeField] private GameObject roofPrefab;
    [SerializeField] private GameObject wallPrefab;
    [SerializeField] private GameObject stairsPrefab;

    [Header("Placement")]
    [SerializeField] private float placeDistance = 5f;
    [SerializeField] private float gridSize = 1f;
    [SerializeField] private LayerMask placementMask = ~0;
    [SerializeField] private float rotationStep = 90f;

    private BuildPiece selectedPiece = BuildPiece.Foundation;
    private float rotationY;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;
        if (player == null)
            player = transform;
    }

    // Эти методы можно назначить на экранные кнопки меню строительства.
    public void SelectFoundation() { selectedPiece = BuildPiece.Foundation; }
    public void SelectCeiling() { selectedPiece = BuildPiece.Ceiling; }
    public void SelectHalfWall() { selectedPiece = BuildPiece.HalfWall; }
    public void SelectRoof() { selectedPiece = BuildPiece.Roof; }
    public void SelectWall() { selectedPiece = BuildPiece.Wall; }
    public void SelectStairs() { selectedPiece = BuildPiece.Stairs; }

    public void RotatePiece()
    {
        rotationY += rotationStep;
        if (rotationY >= 360f) rotationY -= 360f;
    }

    // Назначь этот метод кнопке «Поставить».
    public void PlaceSelectedPiece()
    {
        if (playerCamera == null)
        {
            Debug.LogWarning("BuildSystem: не назначена камера игрока.");
            return;
        }

        GameObject prefab = GetSelectedPrefab();
        if (prefab == null)
        {
            Debug.LogWarning("BuildSystem: назначь префаб выбранной детали в инспекторе Unity.");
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

        Quaternion rotation = Quaternion.Euler(0f, rotationY, 0f);
        Instantiate(prefab, position, rotation);
    }

    private GameObject GetSelectedPrefab()
    {
        switch (selectedPiece)
        {
            case BuildPiece.Foundation: return foundationPrefab;
            case BuildPiece.Ceiling: return ceilingPrefab;
            case BuildPiece.HalfWall: return halfWallPrefab;
            case BuildPiece.Roof: return roofPrefab;
            case BuildPiece.Wall: return wallPrefab;
            case BuildPiece.Stairs: return stairsPrefab;
            default: return null;
        }
    }
}
