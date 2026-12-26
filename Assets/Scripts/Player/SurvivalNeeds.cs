using UnityEngine;
using System;

public class SurvivalNeeds : MonoBehaviour
{
    [Header("Показатели")]
    [SerializeField, Range(0,100)] private float hunger = 100f;
    [SerializeField, Range(0,100)] private float thirst = 100f;
    [SerializeField, Min(0)] private float hungerLossPerMinute = 2f;
    [SerializeField, Min(0)] private float thirstLossPerMinute = 3f;

    [Header("Урон при истощении")]
    [SerializeField] private float damageInterval = 5f;
    [SerializeField] private float damageAtZero = 5f;
    [SerializeField] private Health health;

    public float Hunger => hunger;
    public float Thirst => thirst;
    public event Action OnNeedsChanged;
    private float damageTimer;

    private void Awake()
    {
        if (health == null) health = GetComponent<Health>();
        hunger = Mathf.Clamp(hunger, 0, 100);
        thirst = Mathf.Clamp(thirst, 0, 100);
    }

    private void Update()
    {
        Unity.Netcode.NetworkObject networkObject = GetComponent<Unity.Netcode.NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned &&
            (networkObject.NetworkManager == null || !networkObject.NetworkManager.IsServer)) return;
        if (health != null && health.IsDead) return;
        float oldHunger = hunger, oldThirst = thirst;
        hunger = Mathf.Max(0, hunger - hungerLossPerMinute * Time.deltaTime / 60f);
        thirst = Mathf.Max(0, thirst - thirstLossPerMinute * Time.deltaTime / 60f);
        if (hunger != oldHunger || thirst != oldThirst) OnNeedsChanged?.Invoke();

        if (hunger <= 0 || thirst <= 0)
        {
            damageTimer += Time.deltaTime;
            if (damageTimer >= Mathf.Max(0.2f, damageInterval))
            {
                damageTimer = 0;
                if (health != null) health.TakeDamage(damageAtZero);
            }
        }
        else damageTimer = 0;
    }

    public void Eat(float amount)
    {
        if (amount <= 0) return;
        hunger = Mathf.Clamp(hunger + amount, 0, 100);
        OnNeedsChanged?.Invoke();
    }

    public void Drink(float amount)
    {
        if (amount <= 0) return;
        thirst = Mathf.Clamp(thirst + amount, 0, 100);
        OnNeedsChanged?.Invoke();
    }

    public void SetNeeds(float food, float water)
    {
        hunger = Mathf.Clamp(food, 0, 100);
        thirst = Mathf.Clamp(water, 0, 100);
        OnNeedsChanged?.Invoke();
    }

    public void RestoreNeeds(float food, float water)
    {
        Eat(food);
        Drink(water);
    }
}