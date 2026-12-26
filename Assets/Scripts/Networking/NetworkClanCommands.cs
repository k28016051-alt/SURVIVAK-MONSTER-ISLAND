using Unity.Netcode;
using UnityEngine;

/// <summary>Клиентские запросы к единому серверному ClanSystem на NetworkManager.</summary>
[RequireComponent(typeof(NetworkObject))]
public class NetworkClanCommands : NetworkBehaviour
{
    private ClanSystem ServerClans => NetworkManager.Singleton != null
        ? NetworkManager.Singleton.GetComponent<ClanSystem>() : null;

    public void RequestCreate(string clanName)
    {
        if (IsOwner && IsSpawned) CreateServerRpc(clanName ?? string.Empty);
    }

    public void RequestInvite(NetworkObject target)
    {
        if (IsOwner && IsSpawned && target != null && target.IsSpawned)
            InviteServerRpc(new NetworkObjectReference(target));
    }

    public void RequestAccept(string clanId)
    {
        if (IsOwner && IsSpawned) AcceptServerRpc(clanId ?? string.Empty);
    }

    public void RequestLeave()
    {
        if (IsOwner && IsSpawned) LeaveServerRpc();
    }

    public void RequestKick(NetworkObject target)
    {
        if (IsOwner && IsSpawned && target != null && target.IsSpawned)
            KickServerRpc(new NetworkObjectReference(target));
    }

    public void RequestTransferLeadership(NetworkObject target)
    {
        if (IsOwner && IsSpawned && target != null && target.IsSpawned)
            TransferLeadershipServerRpc(new NetworkObjectReference(target));
    }

    private bool GetActor(out PvPPlayerIdentity identity, out ClanSystem clans)
    {
        identity = GetComponent<PvPPlayerIdentity>();
        clans = ServerClans;
        NetworkPlayerAuthority authority = GetComponent<NetworkPlayerAuthority>();
        return IsServer && IsSpawned && identity != null && authority != null &&
               authority.Health.Value > 0f && clans != null;
    }

    [ServerRpc]
    private void CreateServerRpc(string clanName)
    {
        if (!GetActor(out PvPPlayerIdentity identity, out ClanSystem clans)) return;
        clans.CreateClan(identity.PlayerId, identity.DisplayName, clanName, out string error);
        clans.SyncFactionIdentities();
        if (!string.IsNullOrEmpty(error)) Debug.Log("SURVIVAK clan: " + error);
    }

    [ServerRpc]
    private void InviteServerRpc(NetworkObjectReference reference)
    {
        if (!GetActor(out PvPPlayerIdentity identity, out ClanSystem clans) ||
            !reference.TryGet(out NetworkObject target) || target == null || !target.IsSpawned ||
            Vector3.Distance(transform.position, target.transform.position) > 5f) return;
        PvPPlayerIdentity invited = target.GetComponent<PvPPlayerIdentity>();
        if (invited == null) return;
        clans.Invite(identity.PlayerId, invited.PlayerId, invited.DisplayName, out string error);
        if (!string.IsNullOrEmpty(error)) Debug.Log("SURVIVAK clan: " + error);
    }

    [ServerRpc]
    private void AcceptServerRpc(string clanId)
    {
        if (!GetActor(out PvPPlayerIdentity identity, out ClanSystem clans)) return;
        clans.AcceptInvite(identity.PlayerId, clanId, identity.DisplayName, out string error);
        clans.SyncFactionIdentities();
        if (!string.IsNullOrEmpty(error)) Debug.Log("SURVIVAK clan: " + error);
    }

    [ServerRpc]
    private void LeaveServerRpc()
    {
        if (!GetActor(out PvPPlayerIdentity identity, out ClanSystem clans)) return;
        clans.LeaveClan(identity.PlayerId, out string error);
        clans.SyncFactionIdentities();
        if (!string.IsNullOrEmpty(error)) Debug.Log("SURVIVAK clan: " + error);
    }

    [ServerRpc]
    private void KickServerRpc(NetworkObjectReference reference)
    {
        if (!GetActor(out PvPPlayerIdentity identity, out ClanSystem clans) ||
            !reference.TryGet(out NetworkObject target) || target == null || !target.IsSpawned) return;
        PvPPlayerIdentity kicked = target.GetComponent<PvPPlayerIdentity>();
        if (kicked == null) return;
        clans.Kick(identity.PlayerId, kicked.PlayerId, out string error);
        clans.SyncFactionIdentities();
        if (!string.IsNullOrEmpty(error)) Debug.Log("SURVIVAK clan: " + error);
    }

    [ServerRpc]
    private void TransferLeadershipServerRpc(NetworkObjectReference reference)
    {
        if (!GetActor(out PvPPlayerIdentity identity, out ClanSystem clans) ||
            !reference.TryGet(out NetworkObject target) || target == null || !target.IsSpawned) return;
        PvPPlayerIdentity nextLeader = target.GetComponent<PvPPlayerIdentity>();
        if (nextLeader == null) return;
        clans.TransferLeadership(identity.PlayerId, nextLeader.PlayerId, out string error);
        clans.SyncFactionIdentities();
        if (!string.IsNullOrEmpty(error)) Debug.Log("SURVIVAK clan: " + error);
    }
}
