using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class MobileInventoryPanel : MonoBehaviour
{
    [SerializeField] private ItemInventory inventory;
    [SerializeField] private bool createCanvasAutomatically = true;
    private NetworkItemInventorySync networkInventory;

    private GameObject panel;
    private Text details;
    private Text[] slotTexts;
    private int selected = -1;

    private void Awake()
    {
        if (inventory == null) inventory = GetComponent<ItemInventory>();
        networkInventory = GetComponent<NetworkItemInventorySync>();
    }

    private void Start()
    {
        Unity.Netcode.NetworkObject networkObject = GetComponent<Unity.Netcode.NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned && !networkObject.IsOwner) return;
        if (createCanvasAutomatically) BuildPanel();
        Refresh();
    }

    private void OnEnable()
    {
        if (inventory != null) inventory.OnInventoryChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (inventory != null) inventory.OnInventoryChanged -= Refresh;
    }

    public void TogglePanel()
    {
        Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
        if (GetComponent<Unity.Netcode.NetworkObject>() == null && manager != null && manager.IsClient &&
            manager.LocalClient != null && manager.LocalClient.PlayerObject != null)
        {
            MobileInventoryPanel local = manager.LocalClient.PlayerObject.GetComponent<MobileInventoryPanel>();
            if (local != null && local != this) { local.TogglePanel(); return; }
        }
        if (panel != null) panel.SetActive(!panel.activeSelf);
        Refresh();
    }

    private void BuildPanel()
    {
        GameObject canvasObject = new GameObject("SURVIVAK_InventoryCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        panel = new GameObject("InventoryPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(850, 640);
        panel.GetComponent<Image>().color = new Color(0.035f, 0.045f, 0.06f, 0.96f);

        Text title = MakeText(panel.transform, "ИНВЕНТАРЬ", 28,
            new Vector2(0, 278), new Vector2(800, 48));
        details = MakeText(panel.transform, "Выбери предмет. Второе нажатие перемещает его.",
            17, new Vector2(0, -190), new Vector2(800, 48));

        GameObject grid = new GameObject("Слоты", typeof(RectTransform), typeof(GridLayoutGroup));
        grid.transform.SetParent(panel.transform, false);
        RectTransform gridRect = grid.GetComponent<RectTransform>();
        gridRect.anchorMin = gridRect.anchorMax = new Vector2(0.5f, 0.5f);
        gridRect.anchoredPosition = new Vector2(0, 25);
        gridRect.sizeDelta = new Vector2(790, 310);

        GridLayoutGroup layout = grid.GetComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(122, 70);
        layout.spacing = new Vector2(8, 8);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 6;

        int count = inventory != null ? inventory.SlotCount : 24;
        slotTexts = new Text[count];
        for (int i = 0; i < count; i++)
        {
            int index = i;
            Button button = MakeButton(grid.transform, "Пусто",
                () => Select(index), new Vector2(122, 70));
            slotTexts[i] = button.GetComponentInChildren<Text>();
        }

        MakeButton(panel.transform, "ИСПОЛЬЗОВАТЬ", UseSelected, new Vector2(190, 58))
            .GetComponent<RectTransform>().anchoredPosition = new Vector2(-300, -275);
        MakeButton(panel.transform, "РАЗДЕЛИТЬ", SplitSelected, new Vector2(170, 58))
            .GetComponent<RectTransform>().anchoredPosition = new Vector2(-100, -275);
        MakeButton(panel.transform, "АКВАЛАНГ", ToggleScuba, new Vector2(170, 58))
            .GetComponent<RectTransform>().anchoredPosition = new Vector2(100, -275);
        MakeButton(panel.transform, "ЗАКРЫТЬ", TogglePanel, new Vector2(150, 58))
            .GetComponent<RectTransform>().anchoredPosition = new Vector2(290, -275);

        panel.SetActive(false);
    }

    private Text MakeText(Transform parent, string value, int size,
        Vector2 position, Vector2 dimensions)
    {
        GameObject go = new GameObject("Текст", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;

        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.text = value;
        return text;
    }

    private Button MakeButton(Transform parent, string caption,
        UnityEngine.Events.UnityAction action, Vector2 size)
    {
        GameObject go = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<RectTransform>().sizeDelta = size;
        go.GetComponent<Image>().color = new Color(0.13f, 0.19f, 0.25f, 0.98f);

        Button button = go.GetComponent<Button>();
        button.onClick.AddListener(action);
        Text label = MakeText(go.transform, caption, 16, Vector2.zero, size - new Vector2(8, 8));
        label.raycastTarget = false;
        return button;
    }

    private void Select(int index)
    {
        if (selected >= 0 && selected != index && inventory != null)
        {
            if (IsNetworkedInventory()) networkInventory.RequestMove(selected, index);
            else inventory.MoveOrMerge(selected, index);
        }
        selected = index;
        Refresh();
    }

    private void UseSelected()
    {
        if (inventory == null || selected < 0) return;
        SurvivalNeeds needs = inventory.GetComponent<SurvivalNeeds>();
        if (IsNetworkedInventory()) networkInventory.RequestUse(selected);
        else inventory.UseItem(selected, needs);
        Refresh();
    }

    private void SplitSelected()
    {
        if (inventory != null && selected >= 0)
        {
            if (IsNetworkedInventory()) networkInventory.RequestSplit(selected);
            else inventory.SplitStack(selected);
        }
        Refresh();
    }

    private void ToggleScuba()
    {
        if (inventory == null) return;
        ScubaTankEquipment equipment = inventory.GetComponent<ScubaTankEquipment>();
        if (equipment != null && equipment.IsEquipped)
        {
            if (IsNetworkedInventory()) networkInventory.RequestUnequipScuba();
            else inventory.UnequipScubaTank(equipment.EquippedItem);
        }
        else if (selected >= 0)
        {
            if (IsNetworkedInventory()) networkInventory.RequestEquipScuba(selected);
            else inventory.EquipScubaTank(selected);
        }
        Refresh();
    }

    private bool IsNetworkedInventory()
    {
        Unity.Netcode.NetworkObject networkObject = GetComponent<Unity.Netcode.NetworkObject>();
        return networkObject != null && networkObject.IsSpawned && networkInventory != null;
    }

    private void Refresh()
    {
        if (inventory == null || slotTexts == null) return;
        for (int i = 0; i < slotTexts.Length; i++)
        {
            ItemInventory.Slot slot = inventory.GetSlot(i);
            string label = slot == null || slot.item == null
                ? "ПУСТО"
                : slot.item.ItemName + "\n×" + slot.amount;
            slotTexts[i].text = (i == selected ? "▶ " : "") + label;
        }

        if (details != null)
        {
            ItemInventory.Slot slot = inventory.GetSlot(selected);
            details.text = slot == null || slot.item == null
                ? "Выбери предмет. Второе нажатие перемещает его."
                : slot.item.ItemName + " — " + slot.item.Description + " (" + slot.amount + ")";
        }
    }
}