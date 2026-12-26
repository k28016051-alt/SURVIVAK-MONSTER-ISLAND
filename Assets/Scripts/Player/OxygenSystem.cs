using UnityEngine;
using System;

[DisallowMultipleComponent]
public class OxygenSystem : MonoBehaviour
{
    [Header("Кислород")]
    [SerializeField, Min(1f)] private float maxOxygen = 100f;
    [SerializeField, Min(0.1f)] private float oxygenLossPerSecond = 8f;
    [SerializeField, Min(0.1f)] private float oxygenRestorePerSecond = 18f;
    [SerializeField] private InventoryItemData scubaTankItem;
    [SerializeField, Min(0f)] private float scubaTankOxygenBonus = 100f;

    [Header("Урон при удушье")]
    [SerializeField, Min(0.1f)] private float damageInterval = 2f;
    [SerializeField, Min(0f)] private float damagePerTick = 8f;

    [Header("Связи")]
    [SerializeField] private ThirdPersonPlayer player;
    [SerializeField] private Health health;

    public float CurrentOxygen { get; private set; }
    public float MaxOxygen => maxOxygen + equipmentOxygenBonus + GetCarriedTankBonus();

    private float GetCarriedTankBonus()
    {
        ItemInventory inventory = GetComponent<ItemInventory>();
        bool carryingTank = scubaTankItem != null && scubaTankItem.IsScubaTank && inventory != null && inventory.CountItem(scubaTankItem) > 0;
        return carryingTank ? scubaTankOxygenBonus : 0f;
    }
    private float equipmentOxygenBonus;
    public bool IsDrowning => CurrentOxygen <= 0f;
    public event Action OnOxygenChanged;

    private float damageTimer;

    // Вызывается экипировкой акваланга. Значение — дополнительный запас кислорода.
    public void SetEquipmentOxygenBonus(float bonus)
    {
        equipmentOxygenBonus = Mathf.Max(0f, bonus);
        CurrentOxygen = Mathf.Min(CurrentOxygen, MaxOxygen);
        OnOxygenChanged?.Invoke();
    }

    public void RefillWithEquipment()
    {
        CurrentOxygen = MaxOxygen;
        damageTimer = 0f;
        OnOxygenChanged?.Invoke();
    }

    private void Awake()
    {
        if (player == null) player = GetComponent<ThirdPersonPlayer>();
        if (health == null) health = GetComponent<Health>();
        CurrentOxygen = MaxOxygen;
    }

    private void Update()
    {
        if (health != null && health.IsDead) return;

        bool underwater = player != null && player.IsSwimming;
        float oxygenCap = MaxOxygen;
        float previous = CurrentOxygen;
        CurrentOxygen = Mathf.Min(CurrentOxygen, oxygenCap);

        if (underwater)
            CurrentOxygen = Mathf.Max(0f, CurrentOxygen - oxygenLossPerSecond * Time.deltaTime);
        else
            CurrentOxygen = Mathf.Min(MaxOxygen, CurrentOxygen + oxygenRestorePerSecond * Time.deltaTime);

        if (!Mathf.Approximately(previous, CurrentOxygen))
            OnOxygenChanged?.Invoke();

        if (underwater && CurrentOxygen <= 0f)
        {
            damageTimer += Time.deltaTime;
            if (damageTimer >= damageInterval)
            {
                damageTimer = 0f;
                if (health != null) health.TakeDamage(damagePerTick);
            }
        }
        else
        {
            damageTimer = 0f;
        }
    }

    public void RestoreOxygen(float amount)
    {
        if (amount <= 0f) return;
        CurrentOxygen = Mathf.Min(MaxOxygen, CurrentOxygen + amount);
        OnOxygenChanged?.Invoke();
    }

    public void RefillOxygen()
    {
        CurrentOxygen = MaxOxygen;
        damageTimer = 0f;
        OnOxygenChanged?.Invoke();
    }
}
