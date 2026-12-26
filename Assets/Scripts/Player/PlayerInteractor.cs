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

    [Header("Взаимодействие")]
    [SerializeField] private float interactDistance = 3.5f;
    [SerializeField] private KeyCode testInteractKey = KeyCode.F;

    private float nextAttackTime;
    private FlyingDragonMount mountedDragon;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        if (inventory == null) inventory = GetComponent<Inventory>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        Unity.Netcode.NetworkObject networkObject = GetComponent<Unity.Netcode.NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned && !networkObject.IsOwner) return;
        if (Input.GetKeyDown(testAttackKey)) Attack();
        if (Input.GetKeyDown(testInteractKey)) Interact();
    }

    // Подключи к мобильной кнопке «Взаимодействовать».
    private PlayerInteractor ResolveLocalNetworkInteractor()
    {
        Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
        if (manager == null || !manager.IsClient || manager.LocalClient == null || manager.LocalClient.PlayerObject == null) return this;
        PlayerInteractor local = manager.LocalClient.PlayerObject.GetComponent<PlayerInteractor>();
        return local != null ? local : this;
    }

    public void Interact()
    {
        PlayerInteractor localInteractor = ResolveLocalNetworkInteractor();
        if (localInteractor != this) { localInteractor.Interact(); return; }
        Health ownHealth = GetComponent<Health>();
        if (ownHealth != null && ownHealth.IsDead) return;
        if (playerCamera == null) return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance)) return;

        BearTaming bear = hit.collider.GetComponentInParent<BearTaming>();
        if (bear != null)
        {
            Unity.Netcode.NetworkObject bearNetworkObject = bear.GetComponent<Unity.Netcode.NetworkObject>();
            NetworkCreatureCommands creatureCommands = GetComponent<NetworkCreatureCommands>();
            if (bearNetworkObject != null && bearNetworkObject.IsSpawned)
            {
                if (creatureCommands != null) creatureCommands.RequestFeedBear(bearNetworkObject);
                return;
            }
            ItemInventory bearInventory = GetComponent<ItemInventory>();
            if (bearInventory != null) bear.FeedFood(bearInventory, transform);
            return;
        }

        GodzillaEgg godzillaEgg = hit.collider.GetComponentInParent<GodzillaEgg>();
        if (godzillaEgg != null)
        {
            Unity.Netcode.NetworkObject eggNetworkObject = godzillaEgg.GetComponent<Unity.Netcode.NetworkObject>();
            NetworkCreatureCommands creatureCommands = GetComponent<NetworkCreatureCommands>();
            if (eggNetworkObject != null && eggNetworkObject.IsSpawned)
            {
                if (creatureCommands != null) creatureCommands.RequestIncubateGodzillaEgg(eggNetworkObject);
                return;
            }
            godzillaEgg.BeginIncubation();
            return;
        }

        UnderwaterBaitPickup baitPickup = hit.collider.GetComponentInParent<UnderwaterBaitPickup>();
        if (baitPickup != null)
        {
            ItemInventory baitInventory = GetComponent<ItemInventory>();
            if (baitInventory == null)
            {
                Debug.LogWarning("Добавь ItemInventory на игрока для сбора подводной приманки.");
                return;
            }
            baitPickup.TryCollect(baitInventory);
            return;
        }

        UnderwaterCreatureTaming underwaterCreature = hit.collider.GetComponentInParent<UnderwaterCreatureTaming>();
        if (underwaterCreature != null)
        {
            Unity.Netcode.NetworkObject underwaterNetworkObject = underwaterCreature.GetComponent<Unity.Netcode.NetworkObject>();
            if (underwaterNetworkObject == null) underwaterNetworkObject = underwaterCreature.GetComponentInParent<Unity.Netcode.NetworkObject>();
            NetworkDinosaurTamingCommands underwaterCommands = GetComponent<NetworkDinosaurTamingCommands>();
            if (underwaterNetworkObject != null && underwaterNetworkObject.IsSpawned)
            {
                if (underwaterCommands != null) underwaterCommands.RequestFeed(underwaterNetworkObject);
                return;
            }
            ThirdPersonPlayer swimmer = GetComponent<ThirdPersonPlayer>();
            ItemInventory underwaterInventory = GetComponent<ItemInventory>();
            if (swimmer == null || !swimmer.IsSwimming)
            {
                Debug.Log("SURVIVAK: чтобы приручить подводное существо, нужно находиться в воде.");
                return;
            }
            if (underwaterInventory == null)
            {
                Debug.LogWarning("Добавь ItemInventory на игрока для приручения подводных существ.");
                return;
            }
            underwaterCreature.Feed(underwaterInventory, transform);
            return;
        }

        UnderwaterLootCrate underwaterCrate = hit.collider.GetComponentInParent<UnderwaterLootCrate>();
        if (underwaterCrate != null)
        {
            ItemInventory lootInventory = GetComponent<ItemInventory>();
            if (lootInventory == null)
            {
                Debug.LogWarning("Добавь компонент ItemInventory на игрока, чтобы собирать подводный лут.");
                return;
            }
            if (!underwaterCrate.Open(lootInventory))
                Debug.Log("SURVIVAK: этот ящик уже открыт или инвентарь недоступен.");
            return;
        }

        SurvivalConsumablePickup consumable = hit.collider.GetComponentInParent<SurvivalConsumablePickup>();
        if (consumable != null)
        {
            SurvivalNeeds needs = GetComponent<SurvivalNeeds>();
            if (consumable.TryUse(needs)) return;
        }

        DinosaurTaming taming = hit.collider.GetComponentInParent<DinosaurTaming>();
        ItemInventory itemInventory = GetComponent<ItemInventory>();
        if (taming != null && itemInventory != null)
        {
            if (taming.IsTamed && taming.TryMount(transform))
                mountedDragon = taming.GetComponent<FlyingDragonMount>();
            else
            {
                Unity.Netcode.NetworkObject dinosaurNetworkObject = taming.GetComponent<Unity.Netcode.NetworkObject>();
                if (dinosaurNetworkObject == null) dinosaurNetworkObject = taming.GetComponentInParent<Unity.Netcode.NetworkObject>();
                NetworkDinosaurTamingCommands dinosaurCommands = GetComponent<NetworkDinosaurTamingCommands>();
                if (dinosaurNetworkObject != null && dinosaurNetworkObject.IsSpawned)
                {
                    if (dinosaurCommands != null) dinosaurCommands.RequestFeed(dinosaurNetworkObject);
                    return;
                }
                taming.Feed(itemInventory, transform);
            }
            return;
        }

        FoodGatheringNode foodNode = hit.collider.GetComponentInParent<FoodGatheringNode>();
        if (foodNode != null && itemInventory != null)
        {
            foodNode.Harvest(itemInventory);
            return;
        }

        SleepingBag bag = hit.collider.GetComponentInParent<SleepingBag>();
        if (bag != null)
        {
            bag.SetAsRespawnPoint(ownHealth);
            return;
        }
    }

    public void DismountDragon()
    {
        if (mountedDragon != null) mountedDragon.Dismount();
        mountedDragon = null;
    }

    // Подключи к мобильной кнопке «Удар».
    public void Attack()
    {
        PlayerInteractor localInteractor = ResolveLocalNetworkInteractor();
        if (localInteractor != this) { localInteractor.Attack(); return; }
        Health ownHealth = GetComponent<Health>();
        if (ownHealth != null && ownHealth.IsDead) return;
        if (Time.time < nextAttackTime) return;
        nextAttackTime = Time.time + attackCooldown;
        if (animator != null && !string.IsNullOrEmpty(attackAnimationTrigger))
            animator.SetTrigger(attackAnimationTrigger);

        if (playerCamera == null)
        {
            Debug.LogWarning("Для атаки назначь камеру игрока.");
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, attackDistance)) return;

        Unity.Netcode.NetworkObject selfNetworkObject = GetComponent<Unity.Netcode.NetworkObject>();
        bool networkedPlayer = selfNetworkObject != null && selfNetworkObject.IsSpawned;
        if (networkedPlayer)
        {
            ScrapBarrel networkBarrel = hit.collider.GetComponentInParent<ScrapBarrel>();
            if (networkBarrel != null)
            {
                Unity.Netcode.NetworkObject barrelObject = networkBarrel.GetComponent<Unity.Netcode.NetworkObject>();
                NetworkGameplayCommands gameplay = GetComponent<NetworkGameplayCommands>();
                if (barrelObject != null && barrelObject.IsSpawned && gameplay != null)
                    gameplay.RequestHitScrapBarrel(barrelObject);
                return;
            }

            ResourceNode networkNode = hit.collider.GetComponentInParent<ResourceNode>();
            if (networkNode != null)
            {
                Unity.Netcode.NetworkObject nodeObject = networkNode.GetComponent<Unity.Netcode.NetworkObject>();
                NetworkGameplayCommands gameplay = GetComponent<NetworkGameplayCommands>();
                if (nodeObject != null && nodeObject.IsSpawned && gameplay != null)
                    gameplay.RequestHarvest(nodeObject);
                return;
            }

            Unity.Netcode.NetworkObject targetObject = hit.collider.GetComponentInParent<Unity.Netcode.NetworkObject>();
            NetworkWeaponAuthority weaponAuthority = GetComponent<NetworkWeaponAuthority>();
            if (targetObject != null && targetObject.IsSpawned && weaponAuthority != null)
                weaponAuthority.RequestAttack(targetObject);
            // Сетевой игрок не применяет локальный урон и не собирает ресурсы на клиенте.
            return;
        }

        ScrapBarrel barrel = hit.collider.GetComponentInParent<ScrapBarrel>();
        if (barrel != null)
        {
            if (inventory == null)
            {
                Debug.LogWarning("Добавь компонент Inventory на игрока.");
                return;
            }
            barrel.Hit(attackDamage, inventory);
            return;
        }

        ResourceNode node = hit.collider.GetComponentInParent<ResourceNode>();
        if (node != null)
        {
            if (inventory == null)
            {
                Debug.LogWarning("Добавь компонент Inventory на игрока.");
                return;
            }
            int gathered = node.Harvest();
            if (gathered > 0) inventory.Add(node.Type, gathered);
            return;
        }

        UnderwaterCreatureController underwaterCreature = hit.collider.GetComponentInParent<UnderwaterCreatureController>();
        if (underwaterCreature != null)
        {
            underwaterCreature.TakeDamage(attackDamage);
            return;
        }

        CreatureAI creature = hit.collider.GetComponentInParent<CreatureAI>();
        if (creature != null) { creature.TakeDamage(attackDamage); return; }

        Health targetHealth = hit.collider.GetComponentInParent<Health>();
        if (targetHealth != null) targetHealth.TakeDamage(attackDamage);
    }
}