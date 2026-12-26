using UnityEngine;
using UnityEngine.EventSystems;

public class MobileJoystick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    [SerializeField] private RectTransform joystickArea;
    [SerializeField] private RectTransform joystickHandle;
    [SerializeField] private ThirdPersonPlayer player;
    [SerializeField] private float handleRange = 60f;

    private void Awake()
    {
        if (joystickArea == null)
            joystickArea = transform as RectTransform;
    }

    public void Configure(RectTransform area, RectTransform handle, ThirdPersonPlayer target)
    {
        joystickArea = area;
        joystickHandle = handle;
        player = target;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (joystickArea == null || joystickHandle == null || player == null)
            return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            joystickArea, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            return;

        Vector2 halfSize = joystickArea.rect.size * 0.5f;
        Vector2 normalized = new Vector2(
            halfSize.x > 0 ? localPoint.x / halfSize.x : 0,
            halfSize.y > 0 ? localPoint.y / halfSize.y : 0);

        normalized = Vector2.ClampMagnitude(normalized, 1f);
        joystickHandle.anchoredPosition = normalized * handleRange;
        player.SetMobileMoveInput(normalized);
        NetworkPlayerAuthority networkPlayer = player.GetComponent<NetworkPlayerAuthority>();
        if (networkPlayer == null || !networkPlayer.IsSpawned)
        {
            Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
            if (manager != null && manager.IsClient && manager.LocalClient != null && manager.LocalClient.PlayerObject != null)
                networkPlayer = manager.LocalClient.PlayerObject.GetComponent<NetworkPlayerAuthority>();
        }
        if (networkPlayer != null && networkPlayer.IsOwner) NetworkInputBridge.Set(networkPlayer, normalized);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (joystickHandle != null)
            joystickHandle.anchoredPosition = Vector2.zero;

        if (player != null)
        {
            player.ClearMobileMoveInput();
            NetworkPlayerAuthority networkPlayer = player.GetComponent<NetworkPlayerAuthority>();
            if (networkPlayer == null || !networkPlayer.IsSpawned)
            {
                Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
                if (manager != null && manager.IsClient && manager.LocalClient != null && manager.LocalClient.PlayerObject != null)
                    networkPlayer = manager.LocalClient.PlayerObject.GetComponent<NetworkPlayerAuthority>();
            }
            if (networkPlayer != null && networkPlayer.IsOwner) NetworkInputBridge.Set(networkPlayer, Vector2.zero);
        }
    }
}
