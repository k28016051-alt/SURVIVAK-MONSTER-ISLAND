using UnityEngine;
using UnityEngine.UI;
public class ItemInventoryUI : MonoBehaviour
{
    [SerializeField] private ItemInventory inventory;
    [SerializeField] private Text[] slotLabels;
    [SerializeField] private Text selectedItemText;
    private int selectedSlot=-1;
    private void OnEnable() { if(inventory!=null) inventory.OnInventoryChanged+=Refresh; Refresh(); }
    private void OnDisable() { if(inventory!=null) inventory.OnInventoryChanged-=Refresh; }
    public void SelectSlot(int index) { selectedSlot=index; Refresh(); }
    public void MoveSelectedTo(int targetIndex)
    {
        if(inventory==null || selectedSlot<0) return;
        if(inventory.MoveOrMerge(selectedSlot,targetIndex)) selectedSlot=targetIndex;
        Refresh();
    }
    public void SplitSelectedStack() { if(inventory!=null && selectedSlot>=0) inventory.SplitStack(selectedSlot); Refresh(); }
    // Пока удаляет предмет из инвентаря; физическое выпадение добавим отдельно.
    public void DropOneFromSelected() { if(inventory!=null && selectedSlot>=0) inventory.RemoveFromSlot(selectedSlot,1); Refresh(); }
    public void Refresh()
    {
        if(inventory==null || slotLabels==null) return;
        for(int i=0;i<slotLabels.Length;i++)
        {
            if(slotLabels[i]==null) continue;
            ItemInventory.Slot s=inventory.GetSlot(i);
            string label=s==null || s.item==null ? "Пусто" : s.item.ItemName+" x"+s.amount;
            slotLabels[i].text=(i==selectedSlot ? "▶ " : "")+label;
        }
        if(selectedItemText!=null)
        {
            ItemInventory.Slot s=inventory.GetSlot(selectedSlot);
            selectedItemText.text=s==null || s.item==null ? "Ничего не выбрано" :
                s.item.ItemName+"\n"+s.item.Description+"\nКоличество: "+s.amount;
        }
    }
}