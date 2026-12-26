using UnityEngine;
using UnityEngine.UI;

public class MobileInventoryPanel : MonoBehaviour
{
    [SerializeField] private ItemInventory inventory;
    [SerializeField] private bool createCanvasAutomatically = true;
    private GameObject panel;
    private Text details;
    private Text[] slotTexts;
    private int selected = -1;

    private void Awake()
    {
        if (inventory == null) inventory = GetComponent<ItemInventory>();
    }

    private void Start()
    {
        if (createCanvasAutomatically) BuildPanel();
        Refresh();
    }

    private void OnEnable() { if (inventory != null) inventory.OnInventoryChanged += Refresh; Refresh(); }
    private void OnDisable() { if (inventory != null) inventory.OnInventoryChanged -= Refresh; }

    public void TogglePanel()
    {
        if (panel != null) panel.SetActive(!panel.activeSelf);
        Refresh();
    }

    private void BuildPanel()
    {
        GameObject canvasObject = new GameObject("SURVIVAK_InventoryCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);

        panel = new GameObject("InventoryPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasObject.transform,false);
        RectTransform pr = panel.GetComponent<RectTransform>();
        pr.anchorMin = new Vector2(.5f,.5f); pr.anchorMax = new Vector2(.5f,.5f);
        pr.sizeDelta = new Vector2(850,650);
        panel.GetComponent<Image>().color = new Color(.035f,.045f,.06f,.94f);

        Text title = MakeText(panel.transform,"ИНВЕНТАРЬ",26, new Vector2(0,285),new Vector2(800,50));
        details = MakeText(panel.transform,"Выбери предмет",20,new Vector2(0,-205),new Vector2(800,55));

        GameObject grid = new GameObject("Слоты",typeof(RectTransform),typeof(GridLayoutGroup));
        grid.transform.SetParent(panel.transform,false);
        RectTransform gr = grid.GetComponent<RectTransform>();
        gr.anchorMin=new Vector2(.5f,.5f); gr.anchorMax=new Vector2(.5f,.5f);
        gr.anchoredPosition=new Vector2(0,55); gr.sizeDelta=new Vector2(780,440);
        GridLayoutGroup layout=grid.GetComponent<GridLayoutGroup>();
        layout.cellSize=new Vector2(185,88); layout.spacing=new Vector2(12,10);
        layout.constraint=GridLayoutGroup.Constraint.FixedColumnCount; layout.constraintCount=4;

        slotTexts=new Text[inventory!=null?inventory.SlotCount:24];
        for(int i=0;i<slotTexts.Length;i++)
        {
            int index=i;
            Button button=MakeButton(grid.transform,"Пусто",()=>Select(index),new Vector2(185,88));
            slotTexts[i]=button.GetComponentInChildren<Text>();
        }

        MakeButton(panel.transform,"ИСПОЛЬЗОВАТЬ",UseSelected,new Vector2(230,60)).GetComponent<RectTransform>().anchoredPosition=new Vector2(-250,-275);
        MakeButton(panel.transform,"РАЗДЕЛИТЬ",SplitSelected,new Vector2(200,60)).GetComponent<RectTransform>().anchoredPosition=new Vector2(0,-275);\n        MakeButton(panel.transform,"АКВАЛАНГ",ToggleScuba,new Vector2(200,60)).GetComponent<RectTransform>().anchoredPosition=new Vector2(0,-345);
        MakeButton(panel.transform,"ЗАКРЫТЬ",TogglePanel,new Vector2(200,60)).GetComponent<RectTransform>().anchoredPosition=new Vector2(250,-275);
        panel.SetActive(false);
    }

    private Text MakeText(Transform parent,string value,int size,Vector2 position,Vector2 dimensions)
    {
        GameObject go=new GameObject("Текст",typeof(RectTransform),typeof(Text));
        go.transform.SetParent(parent,false);
        RectTransform rt=go.GetComponent<RectTransform>(); rt.anchoredPosition=position; rt.sizeDelta=dimensions;
        Text t=go.GetComponent<Text>(); t.font=Resources.GetBuiltinResource<Font>("Arial.ttf");
        t.fontSize=size; t.color=Color.white; t.alignment=TextAnchor.MiddleCenter; t.text=value;
        return t;
    }

    private Button MakeButton(Transform parent,string caption,UnityEngine.Events.UnityAction action,Vector2 size)
    {
        GameObject go=new GameObject(caption,typeof(RectTransform),typeof(Image),typeof(Button));
        go.transform.SetParent(parent,false);
        go.GetComponent<RectTransform>().sizeDelta=size;
        go.GetComponent<Image>().color=new Color(.13f,.19f,.25f,.98f);
        Button b=go.GetComponent<Button>(); b.onClick.AddListener(action);
        Text label=MakeText(go.transform,caption,18,Vector2.zero,size);
        label.raycastTarget=false;
        return b;
    }

    private void Select(int index)\n    {\n        if(selected>=0 && selected!=index && inventory!=null) inventory.MoveOrMerge(selected,index);\n        selected=index; Refresh();\n    }
    private void UseSelected()
    {
        if(inventory==null || selected<0) return;
        SurvivalNeeds needs=inventory.GetComponent<SurvivalNeeds>();
        inventory.UseItem(selected,needs); Refresh();
    }
    private void SplitSelected() { if(inventory!=null && selected>=0) inventory.SplitStack(selected); Refresh(); }\n\n    private void ToggleScuba()\n    {\n        if(inventory==null) return;\n        ScubaTankEquipment equipment=inventory.GetComponent<ScubaTankEquipment>();\n        if(equipment!=null && equipment.IsEquipped) inventory.UnequipScubaTank(equipment.EquippedItem);\n        else if(selected>=0) inventory.EquipScubaTank(selected);\n        Refresh();\n    }

    private void Refresh()
    {
        if(inventory==null || slotTexts==null) return;
        for(int i=0;i<slotTexts.Length;i++)
        {
            ItemInventory.Slot s=inventory.GetSlot(i);
            slotTexts[i].text=(i==selected?"▶ ":"")+(s==null||s.item==null?"Пусто":s.item.ItemName+"\nx"+s.amount);
        }
        if(details!=null)
        {
            ItemInventory.Slot s=inventory.GetSlot(selected);
            details.text=s==null||s.item==null?"Выбери предмет":s.item.ItemName+" — "+s.item.Description+" ("+s.amount+")";
        }
    }
}