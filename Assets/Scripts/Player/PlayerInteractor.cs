using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Inventory inventory;
    [SerializeField] private Animator animator;
    [SerializeField] private float attackDistance = 3.5f;
    [SerializeField] private float attackDamage = 10f;
    [SerializeField] private float attackCooldown = 0.6f;
    [SerializeField] private KeyCode testAttackKey = KeyCode.E;
    [SerializeField] private string attackAnimationTrigger = "Attack";

    private float nextAttackTime;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        if (inventory == null)
            inventory = GetComponent<Inventory>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        // Клавиша нужна только для проверки в редакторе Unity.
        // Мобильная кнопка будет вызывать публичный метод Attack().
        if (Input.GetKeyDown(testAttackKey))
            Attack();
    }

    // Подключи этот метод к событию «При нажатии» мобильной кнопки «Атака».
    public void Attack()
    {
        if (Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + attackCooldown;

        if (animator != null && !string.IsNullOrEmpty(attackAnimationTrigger))
            animator.SetTrigger(attackAnimationTrigger);

        if (playerCamera == null)
        {
            Debug.LogWarning("Для атаки назначь камеру игрока.");
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, attackDistance))
            return;

        // Сначала проверяем ресурс: удар по дереву или камню добывает материал.
        ResourceNode node = hit.collider.GetComponentInParent<ResourceNode>();
        if (node != null)
        {
            if (inventory == null)
            {
                Debug.LogWarning("Добавь компонент Inventory на игрока.");
                return;
            }

            int gathered = node.Harvest();
            if (gathered > 0)
                inventory.Add(node.Type, gathered);

            return;
        }

        // Если перед игроком противник с компонентом Health — наносим урон.
        Health targetHealth = hit.collider.GetComponentInParent<Health>();
        if (targetHealth != null)
            targetHealth.TakeDamage(attackDamage);
    }
}
