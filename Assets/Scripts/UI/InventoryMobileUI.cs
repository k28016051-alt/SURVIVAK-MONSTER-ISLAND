using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Автоматическое мобильное окно инвентаря. Добавить на объект игрока.
/// </summary>
[DisallowMultipleComponent]
public class InventoryMobileUI : MonoBehaviour
{
    [SerializeField] private ItemInventory inventory;
    [SerializeField] private SurvivalNeeds survivalNeeds;
    [SerializeField] private ScubaTankEquipment scubaEquipment;
    private NetworkItemInventorySync networkInventory;
    [SerializeField] private bool startClosed = true;

    private Canvas canvas;
    private GameObject panel;
    private Button[] slotButtons;
    private Text[] slotLabels;
    private Text selectionInfo;
    private int selectedSlot = -1;
    private Font uiFont;

    private void Awake()
    {
        if (inventory == null) inventory = GetComponent<ItemInventory>();
        if (survivalNeeds == null) survivalNeeds = GetComponent<SurvivalNeeds>();
        if (scubaEquipment == null) scubaEquipment = GetComponent<ScubaTankEquipment>();
        networkInventory = GetComponent<NetworkItemInventorySync>();
        uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        CreateInterface();
    }

    private void Start() { Refresh(); }

    private void OnEnable()
    {
        if (inventory != null) inventory.OnInventoryChanged += Refresh;
    }

    private void OnDisable()
    {
        if (inventory != null) inventory.OnInventoryChanged -= Refresh;
    }

    private void CreateInterface()
    {
        GameObject canvasObject = new GameObject("SURVIVAK_InventoryCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        if (FindObjectOfType<EventSystem>() == null)
        {
            GameObject events = new GameObject("SURVIVAK_EventSystem",
                typeof(EventSystem), typeof(StandaloneInputModule));
        }

        Button openButton = MakeButton(canvasObject.transform, "РЮКЗАК", new Vector2(1f, 1f),
            new Vector2(-125f, -70f), new Vector2(210f, 72f), TogglePanel);
        openButton.gameObject.name = "Inventory_OpenButton";

        panel = new GameObject("InventoryPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(1160f, 900f);
        panel.GetComponent<Image>().color = new Color(0.035f, 0.055f, 0.075f, 0.96f);

        MakeText(panel.transform, "ИНВЕНТАРЬ", new Vector2(0.5f, 1f),
            new Vector2(0f, -42f), new Vector2(700f, 70f), 38, TextAnchor.MiddleCenter);

        MakeButton(panel.transform, "ЗАКРЫТЬ", new Vector2(1f, 1f),
            new Vector2(-100f, -42f), new Vector2(170f, 64f), TogglePanel);

        selectionInfo = MakeText(panel.transform, "Выбери предмет", new Vector2(0.5f, 1f),
            new Vector2(0f, -105f), new Vector2(1000f, 48f), 22, TextAnchor.MiddleCenter);

        GameObject gridObject = new GameObject("InventorySlots",
            typeof(RectTransform), typeof(GridLayoutGroup));
        gridObject.transform.SetParent(panel.transform, false);
        RectTransform gridRect = gridObject.GetComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0.5f, 1f);
        gridRect.anchorMax = new Vector2(0.5f, 1f);
        gridRect.pivot = new Vector2(0.5f, 1f);
        gridRect.anchoredPosition = new Vector2(0f, -165f);
        gridRect.sizeDelta = new Vector2(1040f, 530f);

        GridLayoutGroup grid = gridObject.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(165f, 118f);
        grid.spacing = new Vector2(8f, 8f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 6;
        grid.childAlignment = TextAnchor.UpperCenter;

        int count = inventory != null ? Mathf.Max(24, inventory.SlotCount) : 24;
        slotButtons = new Button[count];
        slotLabels = new Text[count];
        for (int i = 0; i < count; i++)
        {
            int index = i;
            Button button = MakeButton(gridObject.transform, (i + 1).ToString(),
                Vector2.zero, Vector2.zero, Vector2.zero, () => SelectSlot(index));
            button.gameObject.name = "InventorySlot_" + i;
            slotButtons[i] = button;
            slotLabels[i] = button.GetComponentInChildren<Text>();
            slotLabels[i].fontSize = 17;
            slotLabels[i].alignment = TextAnchor.MiddleCenter;
        }

        MakeButton(panel.transform, "ИСПОЛЬЗОВАТЬ / ЭКИПИРОВАТЬ",
            new Vector2(0f, 0f), new Vector2(250f, 65f), new Vector2(430f, 76f), UseOrEquipSelected);
        MakeButton(panel.transform, "РАЗДЕЛИТЬ СТОПКУ",
            new Vector2(0.5f, 0f), new Vector2(0f, 65f), new Vector2(300f, 76f), SplitSelected);
        MakeButton(panel.transform, "СНЯТЬ АКВАЛАНГ",
            new Vector2(1f, 0f), new Vector2(-245f, 65f), new Vector2(390f, 76f), UnequipScuba);

        panel.SetActive(!startClosed);
    }

    private Button MakeButton(Transform parent, string caption, Vector2 anchor,
        Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        GameObject obj = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        if (size != Vector2.zero) rect.sizeDelta = size;

        Image image = obj.GetComponent<Image>();
        image.color = new Color(0.12f, 0.25f, 0.32f, 0.98f);
        Button button = obj.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);

        Text label = MakeText(obj.transform, caption, Vector2.zero, Vector2.zero,
            Vector2.zero, 20, TextAnchor.MiddleCenter);
        RectTransform textRect = label.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(5f, 3f);
        textRect.offsetMax = new Vector2(-5f, -3f);
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 12;
        label.resizeTextMaxSize = 22;
        label.raycastTarget = false;
        return button;
    }

    private Text MakeText(Transform parent, string value, Vector2 anchor,
        Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
    {
        GameObject obj = new GameObject("Text", typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text text = obj.GetComponent<Text>();
        text.font = uiFont;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.text = value;
        text.raycastTarget = false;
        return text;
    }

    public void TogglePanel()
    {
        if (panel == null) return;
        panel.SetActive(!panel.activeSelf);
        if (panel.activeSelf) Refresh();
    }

    public void OpenPanel()
    {
        if (panel == null) return;
        panel.SetActive(true);
        Refresh();
    }

    public void ClosePanel()
    {
        if (panel != null) panel.SetActive(false);
    }

    private void SelectSlot(int index)
    {
        if (inventory == null) return;
        if (selectedSlot >= 0 && selectedSlot != index)
        {
            if (IsNetworkedInventory()) networkInventory.RequestMove(selectedSlot, index);
            else inventory.MoveOrMerge(selectedSlot, index);
            selectedSlot = -1;
        }
        else selectedSlot = index;
        Refresh();
    }

    private void UseOrEquipSelected()
    {
        if (inventory == null || selectedSlot < 0) return;
        ItemInventory.Slot slot = inventory.GetSlot(selectedSlot);
        if (slot == null || slot.item == null) return;

        if (slot.item.IsConsumable)
        {
            if (IsNetworkedInventory()) networkInventory.RequestUse(selectedSlot);
            else inventory.UseItem(selectedSlot, survivalNeeds);
        }
        else if (slot.item.IsScubaTank)
        {
            if (IsNetworkedInventory()) networkInventory.RequestEquipScuba(selectedSlot);
            else inventory.EquipScubaTank(selectedSlot);
            scubaEquipment = GetComponent<ScubaTankEquipment>();
        }
        else
        {
            selectionInfo.text = slot.item.ItemName + " — нельзя использовать здесь";
        }
        Refresh();
    }

    private void SplitSelected()
    {
        if (inventory != null && selectedSlot >= 0)
        {
            if (IsNetworkedInventory()) networkInventory.RequestSplit(selectedSlot);
            else inventory.SplitStack(selectedSlot);
        }
        Refresh();
    }

    private void UnequipScuba()
    {
        if (inventory == null) return;
        if (scubaEquipment == null) scubaEquipment = GetComponent<ScubaTankEquipment>();
        if (scubaEquipment == null || !scubaEquipment.IsEquipped)
        {
            selectionInfo.text = "Акваланг не экипирован";
            return;
        }
        InventoryItemData tank = scubaEquipment.EquippedItem;
        if (IsNetworkedInventory()) networkInventory.RequestUnequipScuba();
        else if (tank == null || !inventory.UnequipScubaTank(tank))
            selectionInfo.text = "Нет места в инвентаре для акваланга";
        Refresh();
    }

    private bool IsNetworkedInventory()
    {
        Unity.Netcode.NetworkObject networkObject = GetComponent<Unity.Netcode.NetworkObject>();
        return networkObject != null && networkObject.IsSpawned && networkInventory != null;
    }

    private void Refresh()
    {
        if (inventory == null || slotLabels == null) return;
        for (int i = 0; i < slotLabels.Length; i++)
        {
            ItemInventory.Slot slot = inventory.GetSlot(i);
            if (slot == null || slot.item == null)
                slotLabels[i].text = (i + 1) + "\n—";
            else
                slotLabels[i].text = (i + 1) + "\n" + slot.item.ItemName + "\nx" + slot.amount;
            if (slotButtons[i] != null)
            {
                Image image = slotButtons[i].GetComponent<Image>();
                image.color = i == selectedSlot
                    ? new Color(0.18f, 0.42f, 0.48f, 1f)
                    : new Color(0.12f, 0.25f, 0.32f, 0.98f);
            }
        }

        ItemInventory.Slot selected = inventory.GetSlot(selectedSlot);
        if (selectionInfo != null)
        {
            if (selected != null && selected.item != null)
                selectionInfo.text = selected.item.ItemName + "  |  Количество: " + selected.amount +
                    "  |  Нажми другой слот, чтобы переместить";
            else selectionInfo.text = "Выбери предмет. Нажми второй слот для перемещения.";
        }
    }
}
