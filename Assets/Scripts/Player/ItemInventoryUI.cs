using UnityEngine;
using UnityEngine.UI;

public class ItemInventoryUI : MonoBehaviour
{
    [SerializeField] private ItemInventory inventory;
    [SerializeField] private Text[] slotLabels;
    [SerializeField] private Text selectedItemText;
    private int selectedSlot = -1;

    private void OnEnable()
    {
        if (inventory != null) inventory.OnInventoryChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (inventory != null) inventory.OnInventoryChanged -= Refresh;
    }

    public void SelectSlot(int index) { selectedSlot = index; Refresh(); }

    public void MoveSelectedTo(int targetIndex)
    {
        if (inventory == null || selectedSlot < 0) return;
        if (inventory.MoveOrMerge(selectedSlot, targetIndex)) selectedSlot = targetIndex;
        Refresh();
    }

    public void SplitSelectedStack()
    {
        if (inventory != null && selectedSlot >= 0) inventory.SplitStack(selectedSlot);
        Refresh();
    }

    // Подключи эту функцию к мобильной кнопке «Использовать».
    public void UseSelectedItem()
    {
        if (inventory == null || selectedSlot < 0) return;
        SurvivalNeeds needs = inventory.GetComponent<SurvivalNeeds>();
        if (needs == null) return;
        inventory.UseItem(selectedSlot, needs);
        Refresh();
    }

    public void DropOneFromSelected()
    {
        if (inventory != null && selectedSlot >= 0) inventory.RemoveFromSlot(selectedSlot, 1);
        Refresh();
    }

    public void Refresh()
    {
        if (inventory == null || slotLabels == null) return;
        for (int i = 0; i < slotLabels.Length; i++)
        {
            if (slotLabels[i] == null) continue;
            ItemInventory.Slot slot = inventory.GetSlot(i);
            string label = slot == null || slot.item == null
                ? "Пусто" : slot.item.ItemName + " x" + slot.amount;
            slotLabels[i].text = (i == selectedSlot ? "▶ " : "") + label;
        }

        if (selectedItemText != null)
        {
            ItemInventory.Slot slot = inventory.GetSlot(selectedSlot);
            if (slot == null || slot.item == null)
                selectedItemText.text = "Ничего не выбрано";
            else
            {
                string useHint = slot.item.IsConsumable ? "\nМожно использовать" : "";
                selectedItemText.text = slot.item.ItemName + "\n" +
                    slot.item.Description + "\nКоличество: " + slot.amount + useHint;
            }
        }
    }
}