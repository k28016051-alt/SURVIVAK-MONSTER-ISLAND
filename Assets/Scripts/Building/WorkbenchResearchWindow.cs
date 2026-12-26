using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(WorkbenchResearch))]
public class WorkbenchResearchWindow : MonoBehaviour
{
    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private bool createOpenButton = true;

    private WorkbenchResearch research;
    private WorkbenchCrafting crafting;
    private GameObject window;
    private Text resourcesText;
    private Transform listRoot;
    private WorkbenchResearch.ResearchBranch selectedBranch;
    private bool craftingMode;
    private readonly List<GameObject> generatedRows = new List<GameObject>();

    private void Awake()
    {
        research = GetComponent<WorkbenchResearch>();
        crafting = GetComponent<WorkbenchCrafting>();
        if (targetCanvas == null)
        {
            GameObject canvasObject = new GameObject("WorkbenchResearchCanvas");
            targetCanvas = canvasObject.AddComponent<Canvas>();
            targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasObject.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
            canvasObject.AddComponent<GraphicRaycaster>();
        }
        BuildWindow();
        window.SetActive(false);
        if (createOpenButton) CreateOpenButton();
    }

    public void ToggleWindow()
    {
        if (window == null) return;
        window.SetActive(!window.activeSelf);
        if (window.activeSelf) Refresh();
    }
    public void OpenWindow() { if (window != null) { window.SetActive(true); Refresh(); } }
    public void CloseWindow() { if (window != null) window.SetActive(false); }

    private void BuildWindow()
    {
        window = CreatePanel("WorkbenchWindow", targetCanvas.transform, new Vector2(.5f,.5f),
            new Vector2(.5f,.5f), new Vector2(1050,780), new Color(.075f,.09f,.1f,.97f));
        CreateText("ВЕРСТАК — ИЗУЧЕНИЕ И ИЗГОТОВЛЕНИЕ", window.transform, 28, TextAnchor.MiddleCenter,
            new Vector2(.5f,1), new Vector2(.5f,1), new Vector2(900,65), new Vector2(0,-42));
        resourcesText = CreateText("", window.transform, 22, TextAnchor.MiddleCenter,
            new Vector2(.5f,1), new Vector2(.5f,1), new Vector2(900,45), new Vector2(0,-100));

        CreateButton("ИЗУЧЕНИЕ", window.transform, new Vector2(.22f,1), new Vector2(.42f,1),
            new Vector2(230,55), new Vector2(0,-155), () => { craftingMode=false; Refresh(); });
        CreateButton("ИЗГОТОВЛЕНИЕ", window.transform, new Vector2(.58f,1), new Vector2(.78f,1),
            new Vector2(260,55), new Vector2(0,-155), () => { craftingMode=true; Refresh(); });
        CreateButton("ОРУЖИЕ", window.transform, new Vector2(0,1), new Vector2(0,1),
            new Vector2(150,48), new Vector2(100,-225), () => { selectedBranch=WorkbenchResearch.ResearchBranch.Weapons; craftingMode=false; Refresh(); });
        CreateButton("ИНСТРУМЕНТЫ", window.transform, new Vector2(1,1), new Vector2(1,1),
            new Vector2(180,48), new Vector2(-110,-225), () => { selectedBranch=WorkbenchResearch.ResearchBranch.Tools; craftingMode=false; Refresh(); });
        CreateButton("ДИНОЗАВРЫ", window.transform, new Vector2(.5f,1), new Vector2(.5f,1),
            new Vector2(180,48), new Vector2(0,-225), () => { selectedBranch=WorkbenchResearch.ResearchBranch.DinosaurGear; craftingMode=false; Refresh(); });
        CreateButton("ЗАКРЫТЬ", window.transform, new Vector2(1,1), new Vector2(1,1),
            new Vector2(130,48), new Vector2(-85,-35), CloseWindow);

        GameObject list=CreatePanel("ResearchList",window.transform,new Vector2(.5f,0),new Vector2(.5f,0),
            new Vector2(930,480),new Color(.12f,.14f,.15f,1));
        list.GetComponent<RectTransform>().anchoredPosition=new Vector2(0,25);
        GameObject viewport=new GameObject("Viewport",typeof(RectTransform),typeof(Image),typeof(Mask));
        viewport.transform.SetParent(list.transform,false);
        RectTransform viewportRect=viewport.GetComponent<RectTransform>();
        viewportRect.anchorMin=Vector2.zero;viewportRect.anchorMax=Vector2.one;
        viewportRect.offsetMin=Vector2.zero;viewportRect.offsetMax=Vector2.zero;
        viewport.GetComponent<Image>().color=new Color(1,1,1,.01f);
        viewport.GetComponent<Mask>().showMaskGraphic=false;
        GameObject content=new GameObject("Content",typeof(RectTransform));
        content.transform.SetParent(viewport.transform,false);
        RectTransform contentRect=content.GetComponent<RectTransform>();
        contentRect.anchorMin=new Vector2(0,1);contentRect.anchorMax=new Vector2(1,1);
        contentRect.pivot=new Vector2(.5f,1);contentRect.anchoredPosition=Vector2.zero;
        contentRect.sizeDelta=Vector2.zero;
        listRoot=content.transform;
        VerticalLayoutGroup layout=content.AddComponent<VerticalLayoutGroup>();
        layout.padding=new RectOffset(18,18,18,18);layout.spacing=12;
        layout.childControlHeight=true;layout.childForceExpandHeight=false;
        ContentSizeFitter fitter=content.AddComponent<ContentSizeFitter>();
        fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect scroll=list.AddComponent<ScrollRect>();
        scroll.viewport=viewportRect;scroll.content=contentRect;
        scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;
    }

    private void Refresh()
    {
        if (research==null || listRoot==null) return;
        Inventory inv=research.PlayerInventory;
        resourcesText.text="СКРАП: "+(inv!=null?inv.Scrap:0)+"  ДЕРЕВО: "+(inv!=null?inv.Wood:0)+"  КАМЕНЬ: "+(inv!=null?inv.Stone:0)+"  ВОЛОКНО: "+(inv!=null?inv.Fiber:0)+"  МЕТАЛЛ: "+(inv!=null?inv.Metal:0)+"  ВКМ: "+(inv!=null?inv.HighQualityMetal:0);
        foreach(GameObject row in generatedRows) Destroy(row);
        generatedRows.Clear();

        if (!craftingMode)
        {
            foreach(WorkbenchResearch.ResearchRecipe recipe in research.Recipes)
            {
                if(recipe==null || recipe.branch!=selectedBranch) continue;
                bool can=research.IsAvailable(recipe) && research.HasResources(recipe);
                string label=recipe.displayName+"\nЦена: "+recipe.scrapCost+" скрапа, "+recipe.woodCost+" дерева, "+
                    recipe.stoneCost+" камня, "+recipe.fiberCost+" волокна, "+recipe.metalCost+" металла, "+
                    recipe.highQualityMetalCost+" ВКМ\n"+research.GetStatus(recipe);
                GameObject row=CreateButton(label,listRoot,Vector2.zero,Vector2.one,new Vector2(850,100),Vector2.zero,
                    ()=>{ if(research.Research(recipe.itemId)) Refresh(); });
                row.GetComponent<Button>().interactable=can;
                generatedRows.Add(row);
            }
        }
        else
        {
            if(crafting==null)
            {
                generatedRows.Add(CreateText("Добавь компонент WorkbenchCrafting на объект верстака.",listRoot,22,
                    TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,new Vector2(850,100),Vector2.zero).gameObject);
                return;
            }
            for(int i=0;i<crafting.Recipes.Count;i++)
            {
                int index=i;
                WorkbenchCrafting.CraftRecipe recipe=crafting.Recipes[i];
                if(recipe==null) continue;
                string itemName=recipe.displayName;
                string label=itemName+"\nЦена: "+recipe.scrapCost+" скрапа, "+recipe.woodCost+" дерева, "+
                    recipe.stoneCost+" камня, "+recipe.fiberCost+" волокна, "+recipe.metalCost+" металла, "+
                    recipe.highQualityMetalCost+" ВКМ\n"+crafting.GetStatus(recipe);
                GameObject row=CreateButton(label,listRoot,Vector2.zero,Vector2.one,new Vector2(850,100),Vector2.zero,
                    ()=>{ if(crafting.Craft(index)) Refresh(); });
                row.GetComponent<Button>().interactable=crafting.CanCraft(recipe);
                generatedRows.Add(row);
            }
        }
    }

    private void CreateOpenButton() =>
        CreateButton("ВЕРСТАК",targetCanvas.transform,new Vector2(1,0),new Vector2(1,0),
            new Vector2(220,70),new Vector2(-130,65),ToggleWindow);

    private GameObject CreatePanel(string name,Transform parent,Vector2 min,Vector2 max,Vector2 size,Color color)
    {
        GameObject go=new GameObject(name,typeof(RectTransform),typeof(Image));
        go.transform.SetParent(parent,false);
        RectTransform r=go.GetComponent<RectTransform>(); r.anchorMin=min;r.anchorMax=max;r.sizeDelta=size;r.anchoredPosition=Vector2.zero;
        go.GetComponent<Image>().color=color; return go;
    }
    private GameObject CreateButton(string label,Transform parent,Vector2 min,Vector2 max,Vector2 size,Vector2 pos,UnityEngine.Events.UnityAction action)
    {
        GameObject go=new GameObject("Button_"+label,typeof(RectTransform),typeof(Image),typeof(Button));
        go.transform.SetParent(parent,false);
        RectTransform r=go.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.sizeDelta=size;r.anchoredPosition=pos;
        go.GetComponent<Image>().color=new Color(.22f,.31f,.34f,1);
        go.GetComponent<Button>().onClick.AddListener(action);
        Text t=CreateText(label,go.transform,19,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;return go;
    }
    private Text CreateText(string value,Transform parent,int size,TextAnchor align,Vector2 min,Vector2 max,Vector2 dimensions,Vector2 pos)
    {
        GameObject go=new GameObject("Text",typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
        RectTransform r=go.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.sizeDelta=dimensions;r.anchoredPosition=pos;
        Text t=go.GetComponent<Text>();t.text=value;t.font=Resources.GetBuiltinResource<Font>("Arial.ttf");
        t.fontSize=size;t.alignment=align;t.color=Color.white;return t;
    }
}