using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>Stable server-authored player identity and faction data replicated to all clients.</summary>
public class PvPPlayerIdentity : NetworkBehaviour
{
    [Header("PvP")]
    [SerializeField] private string playerId = "";
    [SerializeField] private string displayName = "Игрок";
    [SerializeField] private string factionId = "";
    [SerializeField] private bool friendlyFire;

    private readonly NetworkVariable<FixedString64Bytes> netPlayerId = new NetworkVariable<FixedString64Bytes>(
        default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<FixedString64Bytes> netDisplayName = new NetworkVariable<FixedString64Bytes>(
        default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<FixedString64Bytes> netFactionId = new NetworkVariable<FixedString64Bytes>(
        default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<bool> netFriendlyFire = new NetworkVariable<bool>(false,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public string PlayerId => playerId;
    public string DisplayName => displayName;
    public string FactionId => factionId;

    private void Awake()
    {
        if (string.IsNullOrWhiteSpace(playerId)) playerId = System.Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(displayName)) displayName = gameObject.name;
    }

    public override void OnNetworkSpawn()
    {
        netPlayerId.OnValueChanged += OnIdentityChanged;
        netDisplayName.OnValueChanged += OnIdentityChanged;
        netFactionId.OnValueChanged += OnIdentityChanged;
        netFriendlyFire.OnValueChanged += OnFriendlyFireChanged;
        if (IsServer) PublishIdentity();
        else ApplyNetworkIdentity();
    }

    public override void OnNetworkDespawn()
    {
        netPlayerId.OnValueChanged -= OnIdentityChanged;
        netDisplayName.OnValueChanged -= OnIdentityChanged;
        netFactionId.OnValueChanged -= OnIdentityChanged;
        netFriendlyFire.OnValueChanged -= OnFriendlyFireChanged;
    }

    private void OnIdentityChanged(FixedString64Bytes previous, FixedString64Bytes current) => ApplyNetworkIdentity();
    private void OnFriendlyFireChanged(bool previous, bool current) => friendlyFire = current;

    private void PublishIdentity()
    {
        if (!IsServer || !IsSpawned) return;
        netPlayerId.Value = new FixedString64Bytes(playerId ?? "");
        netDisplayName.Value = new FixedString64Bytes(displayName ?? "Игрок");
        netFactionId.Value = new FixedString64Bytes(factionId ?? "");
        netFriendlyFire.Value = friendlyFire;
    }

    private void ApplyNetworkIdentity()
    {
        if (IsServer) return;
        playerId = netPlayerId.Value.ToString();
        displayName = netDisplayName.Value.ToString();
        factionId = netFactionId.Value.ToString();
        friendlyFire = netFriendlyFire.Value;
    }

    public bool CanDamage(PvPPlayerIdentity target)
    {
        if (target == null || target == this || target.gameObject == gameObject) return false;
        if (friendlyFire) return true;
        return string.IsNullOrWhiteSpace(factionId) ||
            string.IsNullOrWhiteSpace(target.factionId) ||
            !string.Equals(factionId.Trim(), target.factionId.Trim(), System.StringComparison.OrdinalIgnoreCase);
    }

    public void Configure(string newPlayerId, string newDisplayName, string newFactionId)
    {
        if (IsSpawned && !IsServer) return;
        playerId = string.IsNullOrWhiteSpace(newPlayerId) ? System.Guid.NewGuid().ToString("N") : newPlayerId.Trim();
        displayName = string.IsNullOrWhiteSpace(newDisplayName) ? "Игрок" : newDisplayName.Trim();
        factionId = string.IsNullOrWhiteSpace(newFactionId) ? "" : newFactionId.Trim();
        if (IsSpawned && IsServer) PublishIdentity();
    }

    public void SetFactionServer(string newFactionId)
    {
        if (IsSpawned && !IsServer) return;
        factionId = string.IsNullOrWhiteSpace(newFactionId) ? "" : newFactionId.Trim();
        if (IsSpawned && IsServer) PublishIdentity();
    }

    public void SetFactionId(string newFactionId) => SetFactionServer(newFactionId);
}
