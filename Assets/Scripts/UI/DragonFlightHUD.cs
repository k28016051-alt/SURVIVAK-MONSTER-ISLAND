using UnityEngine;
using UnityEngine.UI;

public class DragonFlightHUD : MonoBehaviour
{
    [SerializeField] private bool createAutomatically=true;
    private FlyingDragonMount mount;
    private GameObject controls;
    private void Start(){if(createAutomatically)Build();}
    private void Update()
    {
        if(mount==null || !mount.IsMounted) mount=GetComponentInParent<FlyingDragonMount>();
        if(controls!=null) controls.SetActive(mount!=null && mount.IsMounted);
    }
    private void Build()
    {
        GameObject co=new GameObject("SURVIVAK_DragonControls",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        Canvas c=co.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=120;
        CanvasScaler s=co.GetComponent<CanvasScaler>();s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;s.referenceResolution=new Vector2(1920,1080);
        controls=new GameObject("FlightButtons",typeof(RectTransform));controls.transform.SetParent(co.transform,false);
        RectTransform root=controls.GetComponent<RectTransform>();root.anchorMin=new Vector2(1,0);root.anchorMax=new Vector2(1,0);root.pivot=new Vector2(1,0);root.anchoredPosition=new Vector2(-30,30);root.sizeDelta=new Vector2(500,260);
        AddButton("ВПЕРЁД",new Vector2(-370,180),FlightInputButton.Input.Forward);
        AddButton("НАЗАД",new Vector2(-370,70),FlightInputButton.Input.Backward);
        AddButton("ВЛЕВО",new Vector2(-250,125),FlightInputButton.Input.Left);
        AddButton("ВПРАВО",new Vector2(-130,125),FlightInputButton.Input.Right);
        AddButton("ВВЕРХ",new Vector2(-370,0),FlightInputButton.Input.Up);
        AddButton("ВНИЗ",new Vector2(-250,0),FlightInputButton.Input.Down);
        AddButton("СЛЕЗТЬ",new Vector2(-110,0),FlightInputButton.Input.Dismount);
        controls.SetActive(false);
    }
    private void AddButton(string caption,Vector2 position,FlightInputButton.Input input)
    {
        GameObject go=new GameObject(caption,typeof(RectTransform),typeof(Image),typeof(FlightInputButton));
        go.transform.SetParent(controls.transform,false);
        RectTransform rt=go.GetComponent<RectTransform>();rt.anchorMin=new Vector2(1,0);rt.anchorMax=new Vector2(1,0);rt.pivot=new Vector2(1,0);rt.anchoredPosition=position;rt.sizeDelta=new Vector2(110,75);
        go.GetComponent<Image>().color=new Color(.08f,.18f,.25f,.82f);
        Text label=new GameObject("Текст",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(go.transform,false);RectTransform tr=label.GetComponent<RectTransform>();tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;tr.offsetMin=Vector2.zero;tr.offsetMax=Vector2.zero;
        label.font=Resources.GetBuiltinResource<Font>("Arial.ttf");label.fontSize=16;label.alignment=TextAnchor.MiddleCenter;label.color=Color.white;label.text=caption;label.raycastTarget=false;
        go.GetComponent<FlightInputButton>().Configure(this,input);
    }
    public void Apply(FlightInputButton.Input input,bool pressed)
    {
        if(mount==null)mount=GetComponentInParent<FlyingDragonMount>();
        if(mount==null)return;
        float v=pressed?1f:0f;
        switch(input)
        {
            case FlightInputButton.Input.Forward:mount.SetForward(v);break;
            case FlightInputButton.Input.Backward:mount.SetForward(-v);break;
            case FlightInputButton.Input.Left:mount.SetTurn(-v);break;
            case FlightInputButton.Input.Right:mount.SetTurn(v);break;
            case FlightInputButton.Input.Up:mount.SetVertical(v);break;
            case FlightInputButton.Input.Down:mount.SetVertical(-v);break;
            case FlightInputButton.Input.Dismount:if(pressed)mount.Dismount();break;
        }
    }
}