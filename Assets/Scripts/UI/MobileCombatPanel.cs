using UnityEngine;
using UnityEngine.UI;

// Автоматическая мобильная панель боя: быстрые слоты, атака и состояние экипировки.
public class MobileCombatPanel : MonoBehaviour
{
    [SerializeField] private ItemInventory inventory;
    [SerializeField] private WeaponCombatController combat;
    [SerializeField] private CombatArmor armor;
    [SerializeField] private bool createCanvasAutomatically = true;
    [SerializeField, Min(0.1f)] private float refreshInterval = 0.25f;

    private Text weaponStatus;
    private Text armorStatus;
    private Text[] quickSlotLabels = new Text[4];
    private float refreshTimer;

    private void Awake()
    {
        if (inventory == null) inventory = GetComponent<ItemInventory>();
        if (combat == null) combat = GetComponent<WeaponCombatController>();
        if (armor == null) armor = GetComponent<CombatArmor>();
    }

    private void Start()
    {
        if (createCanvasAutomatically) BuildPanel();
        Refresh();
    }

    private void Update()
    {
        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer >= refreshInterval)
        {
            refreshTimer = 0f;
            Refresh();
        }
    }

    private void BuildPanel()
    {
        GameObject canvasObject = new GameObject("SURVIVAK_CombatCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject("CombatPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 0f);
        panelRect.anchorMax = new Vector2(1f, 0f);
        panelRect.pivot = new Vector2(1f, 0f);
        panelRect.anchoredPosition = new Vector2(-24f, 24f);
        panelRect.sizeDelta = new Vector2(390f, 330f);
        panel.GetComponent<Image>().color = new Color(0.025f, 0.035f, 0.05f, 0.82f);

        weaponStatus = MakeText(panel.transform, "ОРУЖИЕ: нет", new Vector2(0f, 135f), new Vector2(360f, 38f), 19);
        armorStatus = MakeText(panel.transform, "БРОНЯ: нет", new Vector2(0f, 98f), new Vector2(360f, 32f), 16);

        for (int i = 0; i < 4; i++)
        {
            int slotIndex = i;
            Vector2 pos = new Vector2(i % 2 == 0 ? -92f : 92f, i < 2 ? 42f : -30f);
            Button button = MakeButton(panel.transform, "Слот " + (i + 1), pos,
                new Vector2(170f, 62f), () => EquipSlot(slotIndex));
            quickSlotLabels[i] = button.GetComponentInChildren<Text>();
        }

        MakeButton(panel.transform, "АТАКА / ИСПОЛЬЗОВАТЬ",
            new Vector2(0f, -112f), new Vector2(350f, 64f), UseEquipped);
    }

    private Text MakeText(Transform parent, string value, Vector2 position, Vector2 size, int fontSize)
    {
        GameObject go = new GameObject("StatusText", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = value;
        text.raycastTarget = false;
        return text;
    }

    private Button MakeButton(Transform parent, string caption, Vector2 position,
        Vector2 size, UnityEngine.Events.UnityAction action)
    {
        GameObject go = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(0.12f, 0.22f, 0.3f, 0.98f);
        Button button = go.GetComponent<Button>();
        button.onClick.AddListener(action);

        GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
        labelObject.transform.SetParent(go.transform, false);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(5f, 3f);
        labelRect.offsetMax = new Vector2(-5f, -3f);
        Text label = labelObject.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = 17;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.text = caption;
        label.raycastTarget = false;
        return button;
    }

    public void EquipSlot(int index)
    {
        if (combat == null || inventory == null) return;
        bool equipped = combat.EquipFromInventory(index);
        if (!equipped) Debug.Log("В этом слоте нет экипируемого оружия или брони.");
        Refresh();
    }

    public void UseEquipped()
    {
        if (combat != null) combat.UseEquipped();
        Refresh();
    }

    private void Refresh()
    {
        if (inventory != null)
        {
            for (int i = 0; i < quickSlotLabels.Length; i++)
            {
                if (quickSlotLabels[i] == null) continue;
                ItemInventory.Slot slot = inventory.GetSlot(i);
                quickSlotLabels[i].text = slot == null || slot.item == null
                    ? "Слот " + (i + 1) + "\nПусто"
                    : (slot.item.CombatItem != null ? slot.item.CombatItem.DisplayName : slot.item.ItemName)
                      + "\nx" + slot.amount;
            }
        }

        if (weaponStatus != null)
        {
            if (combat == null || combat.EquippedItem == null) weaponStatus.text = "ОРУЖИЕ: не выбрано";
            else weaponStatus.text = combat.EquippedItem.DisplayName + " | прочность "
                + Mathf.CeilToInt(combat.CurrentDurability) + "/" + Mathf.CeilToInt(combat.EquippedItem.Durability);
        }

        if (armorStatus != null)
        {
            if (armor == null || armor.EquippedArmor == null) armorStatus.text = "БРОНЯ: не надета";
            else armorStatus.text = armor.EquippedArmor.DisplayName + " | прочность "
                + Mathf.CeilToInt(armor.CurrentDurability) + "/" + Mathf.CeilToInt(armor.EquippedArmor.Durability);
        }
    }
}
