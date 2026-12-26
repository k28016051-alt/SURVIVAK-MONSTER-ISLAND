using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Server-authoritative player movement, health and replicated inventory snapshot.
/// Put this on the player NetworkObject prefab together with CharacterController and NetworkTransform.
/// </summary>
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(CharacterController))]
public class NetworkPlayerAuthority : NetworkBehaviour
{
    public struct InventoryEntry : INetworkSerializable, IEquatable<InventoryEntry>
    {
        public FixedString64Bytes itemId;
        public int amount;
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        { serializer.SerializeValue(ref itemId); serializer.SerializeValue(ref amount); }
        public bool Equals(InventoryEntry other) => itemId.Equals(other.itemId) && amount == other.amount;
    }

    public NetworkList<InventoryEntry> Inventory { get; private set; }
    public NetworkVariable<float> Health = new NetworkVariable<float>(100f,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<float> Hunger = new NetworkVariable<float>(100f,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<float> Thirst = new NetworkVariable<float>(100f,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<bool> Crouching = new NetworkVariable<bool>(false,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    [SerializeField, Min(0.1f)] private float moveSpeed = 5f;
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField, Min(1f)] private float maxInputMagnitude = 1f;
    [SerializeField, Min(1f)] private float attackRange = 4f;
    [SerializeField, Min(1f)] private float maxAttackDamage = 60f;

    private CharacterController controller;
    private Vector2 pendingMove;
    private float pendingYaw;
    private float nextInputSend;
    private float verticalVelocity;
    private bool controlsEnabled = true;
    private bool jumpRequested;
    private float standingHeight = 1.8f;
    private Vector3 standingCenter = new Vector3(0f, 0.9f, 0f);
    [SerializeField, Min(0.5f)] private float crouchHeight = 1.1f;
    [SerializeField, Min(0.1f)] private float crouchSpeedMultiplier = 0.55f;
    [SerializeField, Min(0.5f)] private float jumpHeight = 2.2f;
    private float nextServerAttackTime;
    private float nextNeedsSync;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (controller != null) { standingHeight = controller.height; standingCenter = controller.center; }
        Inventory = new NetworkList<InventoryEntry>();
    }

    public override void OnNetworkSpawn()
    {
        ThirdPersonPlayer oldMovement = GetComponent<ThirdPersonPlayer>();
        if (oldMovement != null) oldMovement.enabled = !IsSpawned;
        if (IsServer)
        {
            Health.Value = maxHealth;
            SurvivalNeeds needs = GetComponent<SurvivalNeeds>();
            if (needs != null) { Hunger.Value = needs.Hunger; Thirst.Value = needs.Thirst; }
        }
        Hunger.OnValueChanged += OnNeedsChanged;
        Thirst.OnValueChanged += OnNeedsChanged;
        Crouching.OnValueChanged += OnCrouchChanged;
        Health.OnValueChanged += OnHealthChanged;
        ApplyNeeds();
        ApplyHealth();
        if (IsOwner && oldMovement != null) oldMovement.enabled = false;
    }

    public override void OnNetworkDespawn()
    {
        Hunger.OnValueChanged -= OnNeedsChanged;
        Thirst.OnValueChanged -= OnNeedsChanged;
        Crouching.OnValueChanged -= OnCrouchChanged;
        Health.OnValueChanged -= OnHealthChanged;
    }

    private void OnNeedsChanged(float previous, float current) => ApplyNeeds();
    private void OnHealthChanged(float previous, float current) => ApplyHealth();
    private void OnCrouchChanged(bool previous, bool current) => ApplyCrouch();

    private void ApplyCrouch()
    {
        if (controller == null) return;
        controller.height = Crouching.Value ? crouchHeight : standingHeight;
        controller.center = Crouching.Value
            ? new Vector3(standingCenter.x, crouchHeight * 0.5f, standingCenter.z)
            : standingCenter;
    }

    private void ApplyHealth()
    {
        if (IsServer) return;
        global::Health legacyHealth = GetComponent<global::Health>();
        if (legacyHealth != null) legacyHealth.ApplyNetworkState(Health.Value);
    }

    private void ApplyNeeds()
    {
        if (IsServer) return;
        SurvivalNeeds needs = GetComponent<SurvivalNeeds>();
        if (needs != null) needs.SetNeeds(Hunger.Value, Thirst.Value);
    }

    private void Update()
    {
        if (IsServer && IsSpawned && Time.unscaledTime >= nextNeedsSync)
        {
            nextNeedsSync = Time.unscaledTime + 0.25f;
            SurvivalNeeds needs = GetComponent<SurvivalNeeds>();
            if (needs != null) { Hunger.Value = needs.Hunger; Thirst.Value = needs.Thirst; }
        }
        // Mirror legacy server-side Health (bosses, drowning, fall damage, respawn) into the replicated value.
        if (IsServer && IsSpawned)
        {
            global::Health legacyHealth = GetComponent<global::Health>();
            if (legacyHealth != null && Mathf.Abs(Health.Value - legacyHealth.CurrentHealth) > 0.01f)
                Health.Value = Mathf.Clamp(legacyHealth.CurrentHealth, 0f, maxHealth);
        }
        if (!IsSpawned || !IsOwner || !controlsEnabled) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        ThirdPersonPlayer legacy = GetComponent<ThirdPersonPlayer>();
        // MobileJoystick continues to write into the legacy controller; expose its input through this method instead.
        if (legacy != null) input = NetworkInputBridge.Consume(this, input);

        input = Vector2.ClampMagnitude(input, maxInputMagnitude);
        float yaw = cam.transform.eulerAngles.y;
        if (Time.unscaledTime >= nextInputSend)
        {
            nextInputSend = Time.unscaledTime + 0.05f;
            SubmitMovementServerRpc(input, yaw);
        }
    }

    public void RequestJump()
    {
        if (IsOwner && IsSpawned) JumpServerRpc();
    }

    public void RequestCrouch()
    {
        if (IsOwner && IsSpawned) ToggleCrouchServerRpc();
    }

    [ServerRpc]
    private void JumpServerRpc()
    {
        if (!IsServer || Health.Value <= 0f || controller == null || !controller.isGrounded || Crouching.Value) return;
        jumpRequested = true;
    }

    [ServerRpc]
    private void ToggleCrouchServerRpc()
    {
        if (!IsServer || Health.Value <= 0f) return;
        Crouching.Value = !Crouching.Value;
        ApplyCrouch();
    }

    [ServerRpc]
    private void SubmitMovementServerRpc(Vector2 input, float yaw)
    {
        if (Health.Value <= 0f) return;
        pendingMove = Vector2.ClampMagnitude(input, 1f);
        pendingYaw = yaw;
    }

    private void FixedUpdate()
    {
        if (!IsServer || !IsSpawned || controller == null || Health.Value <= 0f) return;
        transform.rotation = Quaternion.Euler(0f, pendingYaw, 0f);
        Vector3 forward = Quaternion.Euler(0f, pendingYaw, 0f) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0f, pendingYaw, 0f) * Vector3.right;
        float speed = moveSpeed * (Crouching.Value ? crouchSpeedMultiplier : 1f);
        Vector3 move = (forward * pendingMove.y + right * pendingMove.x) * speed;
        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        if (jumpRequested && controller.isGrounded && !Crouching.Value)
            verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -Physics.gravity.y);
        jumpRequested = false;
        verticalVelocity += Physics.gravity.y * Time.fixedDeltaTime;
        move.y = verticalVelocity;
        controller.Move(move * Time.fixedDeltaTime);
    }

    public void RequestAttack(NetworkObject target, float requestedDamage)
    {
        if (!IsOwner || target == null || !target.IsSpawned) return;
        AttackServerRpc(new NetworkObjectReference(target), Mathf.Clamp(requestedDamage, 1f, maxAttackDamage));
    }

    [ServerRpc]
    private void AttackServerRpc(NetworkObjectReference targetReference, float requestedDamage)
    {
        if (Health.Value <= 0f || Time.time < nextServerAttackTime ||
            !targetReference.TryGet(out NetworkObject target) || target == null) return;
        nextServerAttackTime = Time.time + 0.6f;
        Vector3 origin = transform.position + Vector3.up;
        Vector3 destination = target.transform.position + Vector3.up;
        float distance = Vector3.Distance(origin, destination);
        if (distance > attackRange) return;
        RaycastHit[] obstructions = Physics.RaycastAll(origin, (destination - origin).normalized,
            Mathf.Max(0f, distance - 0.25f));
        foreach (RaycastHit obstruction in obstructions)
            if (obstruction.transform.root != transform.root &&
                obstruction.transform.root != target.transform.root) return;

        PvPPlayerIdentity attackerIdentity = GetComponent<PvPPlayerIdentity>();
        PvPPlayerIdentity targetIdentity = target.GetComponent<PvPPlayerIdentity>();
        if (targetIdentity != null && (attackerIdentity == null || !attackerIdentity.CanDamage(targetIdentity))) return;

        float validatedDamage = Mathf.Clamp(requestedDamage, 1f, maxAttackDamage);
        CreatureAI creature = target.GetComponent<CreatureAI>();
        if (creature != null) { creature.TakeDamage(validatedDamage); return; }
        CombatStructureHealth structure = target.GetComponent<CombatStructureHealth>();
        if (structure != null)
        {
            structure.TakeDamage(validatedDamage, null);
            return;
        }
        Health targetHealth = target.GetComponent<Health>();
        if (targetHealth != null) targetHealth.TakeDamage(validatedDamage, gameObject);
        NetworkPlayerAuthority targetAuthority = target.GetComponent<NetworkPlayerAuthority>();
        if (targetAuthority != null && targetHealth != null)
            targetAuthority.Health.Value = Mathf.Clamp(targetHealth.CurrentHealth, 0f, targetAuthority.maxHealth);
    }

    public bool ServerSetInventorySlot(int slot, string itemId, int amount)
    {
        if (!IsServer || slot < 0 || slot >= 24 || amount < 0 || amount > 9999) return false;
        while (Inventory.Count <= slot) Inventory.Add(new InventoryEntry());
        Inventory[slot] = new InventoryEntry {
            itemId = string.IsNullOrWhiteSpace(itemId) ? default : new FixedString64Bytes(itemId.Trim()),
            amount = string.IsNullOrWhiteSpace(itemId) ? 0 : amount
        };
        return true;
    }

    public bool ServerTryChangeItem(string itemId, int delta)
    {
        if (!IsServer || string.IsNullOrWhiteSpace(itemId) || delta == 0) return false;
        int index = -1;
        for (int i = 0; i < Inventory.Count; i++)
            if (Inventory[i].itemId.ToString() == itemId) { index = i; break; }
        if (index >= 0)
        {
            InventoryEntry entry = Inventory[index];
            if (entry.amount + delta < 0 || entry.amount + delta > 9999) return false;
            entry.amount += delta;
            if (entry.amount == 0) entry.itemId = default;
            Inventory[index] = entry;
            return true;
        }
        if (delta < 0) return false;
        for (int i = 0; i < 24; i++)
        {
            if (i < Inventory.Count && Inventory[i].amount > 0) continue;
            ServerSetInventorySlot(i, itemId, delta);
            return true;
        }
        return false;
    }

    public void ServerSetHealth(float value)
    {
        if (IsServer) Health.Value = Mathf.Clamp(value, 0f, maxHealth);
    }
}

/// <summary>Adapter point for mobile controls; existing local movement is not network-authoritative.</summary>
public static class NetworkInputBridge
{
    private static Vector2 latest;
    private static NetworkPlayerAuthority owner;
    public static void Set(NetworkPlayerAuthority target, Vector2 value) { owner = target; latest = Vector2.ClampMagnitude(value, 1f); }
    public static Vector2 Consume(NetworkPlayerAuthority target, Vector2 fallback)
        => owner == target ? latest : fallback;
}
