using UnityEngine;

public class Health : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private bool destroyWhenHealthIsZero = false;

    public float CurrentHealth { get; private set; }

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public void TakeDamage(float damage)
    {
        if (damage <= 0f || CurrentHealth <= 0f)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
        Debug.Log($"{name}: здоровье {CurrentHealth}/{maxHealth}");

        if (CurrentHealth <= 0f)
        {
            if (destroyWhenHealthIsZero)
                Destroy(gameObject);
            else
                gameObject.SetActive(false);
        }
    }
}
