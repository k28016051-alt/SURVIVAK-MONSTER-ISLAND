using UnityEngine;
using UnityEngine.EventSystems;

public class FlightInputButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public enum Input { Forward, Backward, Left, Right, Up, Down, Dismount }
    private DragonFlightHUD owner;
    private Input input;
    public void Configure(DragonFlightHUD hud,Input buttonInput){owner=hud;input=buttonInput;}
    public void OnPointerDown(PointerEventData eventData){if(owner!=null)owner.Apply(input,true);}
    public void OnPointerUp(PointerEventData eventData){if(owner!=null)owner.Apply(input,false);}
    public void OnPointerExit(PointerEventData eventData){if(owner!=null)owner.Apply(input,false);}
}