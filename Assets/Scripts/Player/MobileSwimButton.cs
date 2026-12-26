using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Кнопка удержания всплытия или погружения на мобильном экране.</summary>
public class MobileSwimButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private ThirdPersonPlayer player;
    [SerializeField] private bool swimUp = true;

    public void Configure(ThirdPersonPlayer target, bool moveUp)
    {
        player = target;
        swimUp = moveUp;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (player == null) return;
        if (swimUp) player.SwimUp();
        else player.SwimDown();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (player != null) player.StopSwimVertical();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (player != null) player.StopSwimVertical();
    }
}