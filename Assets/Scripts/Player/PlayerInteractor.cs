using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Inventory inventory;
    [SerializeField] private float interactDistance = 3.5f;
    [SerializeField] private KeyCode harvestKey = KeyCode.E;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        if (inventory == null)
            inventory = GetComponent<Inventory>();
    }

    private void Update()
    {
        // Keyboard input is for the first desktop prototype.
        // A visible Android touch button will be added in a later step.
        if (Input.GetKeyDown(harvestKey))
            TryHarvest();
    }

    public void TryHarvest()
    {
        if (playerCamera == null || inventory == null)
        {
            Debug.LogWarning("PlayerInteractor needs a Camera and an Inventory component.");
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance))
            return;

        ResourceNode node = hit.collider.GetComponentInParent<ResourceNode>();
        if (node == null)
            return;

        int gathered = node.Harvest();
        if (gathered > 0)
            inventory.Add(node.Type, gathered);
    }
}
