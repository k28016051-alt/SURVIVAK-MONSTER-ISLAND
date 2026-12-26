using System;
using System.Collections.Generic;
using UnityEngine;
public class ItemInventory : MonoBehaviour
{
    [Serializable] public class Slot { public InventoryItemData item; [Min(0)] public int amount; }
    [SerializeField, Min(1)] private int slotCount = 24;
    [SerializeField] private List<Slot> slots = new List<Slot>();
    public int SlotCount => slots.Count;
    public Slot GetSlot(int index) => index >= 0 && index < slots.Count ? slots[index] : null;
    public event Action OnInventoryChanged;
    private void Awake()
    {
        while (slots.Count < slotCount) slots.Add(new Slot());
        while (slots.Count > slotCount) slots.RemoveAt(slots.Count - 1);
    }
    // Возвращает количество, которое не поместилось.
    public int AddItem(InventoryItemData item, int amount)
    {
        if (item == null || amount <= 0) return amount;
        for (int i=0; i<slots.Count && amount>0; i++)
        {
            Slot s=slots[i]; if(s.item!=item || s.amount>=item.MaxStack) continue;
            int n=Mathf.Min(amount,item.MaxStack-s.amount); s.amount+=n; amount-=n;
        }
        for (int i=0; i<slots.Count && amount>0; i++)
        {
            Slot s=slots[i]; if(s.item!=null) continue;
            int n=Mathf.Min(amount,item.MaxStack); s.item=item; s.amount=n; amount-=n;
        }
        OnInventoryChanged?.Invoke(); return amount;
    }
    public bool RemoveFromSlot(int index,int amount)
    {
        Slot s=GetSlot(index); if(s==null || s.item==null || amount<=0 || s.amount<amount) return false;
        s.amount-=amount; if(s.amount==0) s.item=null;
        OnInventoryChanged?.Invoke(); return true;
    }
    public bool MoveOrMerge(int from,int to)
    {
        if(from==to) return false; Slot a=GetSlot(from), b=GetSlot(to);
        if(a==null || b==null || a.item==null) return false;
        if(b.item==null) { b.item=a.item; b.amount=a.amount; a.item=null; a.amount=0; }
        else if(b.item==a.item && b.amount<b.item.MaxStack)
        {
            int n=Mathf.Min(a.amount,b.item.MaxStack-b.amount); b.amount+=n; a.amount-=n;
            if(a.amount==0) a.item=null;
        }
        else { InventoryItemData item=a.item; int n=a.amount; a.item=b.item; a.amount=b.amount; b.item=item; b.amount=n; }
        OnInventoryChanged?.Invoke(); return true;
    }
    public bool SplitStack(int index)
    {
        Slot s=GetSlot(index); if(s==null || s.item==null || s.amount<2) return false;
        for(int i=0;i<slots.Count;i++) if(i!=index && slots[i].item==null)
        {
            int half=s.amount/2; s.amount-=half; slots[i].item=s.item; slots[i].amount=half;
            OnInventoryChanged?.Invoke(); return true;
        }
        return false;
    }
}