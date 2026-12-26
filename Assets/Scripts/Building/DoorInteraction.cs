using UnityEngine;

public class DoorInteraction : MonoBehaviour
{
    [Header("Поиск двери")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private LayerMask doorLayers = ~0;

    [Header("Панель кодового замка")]
    [SerializeField] private GameObject keypadPanel;
    [SerializeField] private DoorKeypad keypad;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        if (keypadPanel != null)
            keypadPanel.SetActive(false);
    }

    // Назначь этот метод кнопке «Взаимодействовать» на экране телефона.
    public void TryInteract()
    {
        if (playerCamera == null)
        {
            Debug.LogWarning("DoorInteraction: не назначена камера игрока.");
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance, doorLayers))
            return;

        DoorLock door = hit.collider.GetComponentInParent<DoorLock>();
        if (door == null)
            return;

        if (keypad == null || keypadPanel == null)
        {
            Debug.LogWarning("DoorInteraction: назначь DoorKeypad и панель замка.");
            return;
        }

        keypad.SetTargetDoor(door);
        keypadPanel.SetActive(true);
    }

    public void CloseKeypad()
    {
        if (keypadPanel != null)
            keypadPanel.SetActive(false);
    }
}
