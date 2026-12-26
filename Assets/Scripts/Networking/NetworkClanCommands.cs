using Unity.Netcode;
using UnityEngine;

/// <summary>Клиентские запросы к единому серверному ClanSystem на NetworkManager.</summary>
[RequireComponent(typeof(NetworkObject))]
public class NetworkClanCommands : NetworkBehaviour
{
    private float nextRequestTime;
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

    public void RequestAcceptFirstInvite()
    {
        if (IsOwner && IsSpawned) AcceptFirstInviteServerRpc();
    }

    public void RequestPromote(NetworkObject target)
    {
        if (IsOwner && IsSpawned && target != null && target.IsSpawned)
            PromoteServerRpc(new NetworkObjectReference(target));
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
        if (!IsServer || !IsSpawned || identity == null || authority == null ||
            authority.Health.Value <= 0f || clans == null || Time.time < nextRequestTime) return false;
        nextRequestTime = Time.time + 0.3f;
        return true;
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
    private void AcceptFirstInviteServerRpc()
    {
        if (!GetActor(out PvPPlayerIdentity identity, out ClanSystem clans)) return;
        foreach (ClanSystem.Clan clan in clans.Clans)
        {
            if (clan == null || clan.invitations == null) continue;
            bool invited = clan.invitations.Exists(invite => invite != null && invite.invitedPlayerId == identity.PlayerId);
            if (!invited) continue;
            clans.AcceptInvite(identity.PlayerId, clan.id, identity.DisplayName, out string error);
            clans.SyncFactionIdentities();
            if (!string.IsNullOrEmpty(error)) Debug.Log("SURVIVAK clan: " + error);
            return;
        }
        Debug.Log("SURVIVAK clan: приглашений нет.");
    }

    [ServerRpc]
    private void PromoteServerRpc(NetworkObjectReference reference)
    {
        if (!GetActor(out PvPPlayerIdentity identity, out ClanSystem clans) ||
            !TryGetNearbyPlayer(reference, identity, out PvPPlayerIdentity promoted)) return;
        clans.Promote(identity.PlayerId, promoted.PlayerId, out string error);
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
            !TryGetNearbyPlayer(reference, identity, out PvPPlayerIdentity kicked)) return;
        clans.Kick(identity.PlayerId, kicked.PlayerId, out string error);
        clans.SyncFactionIdentities();
        if (!string.IsNullOrEmpty(error)) Debug.Log("SURVIVAK clan: " + error);
    }

    [ServerRpc]
    private void TransferLeadershipServerRpc(NetworkObjectReference reference)
    {
        if (!GetActor(out PvPPlayerIdentity identity, out ClanSystem clans) ||
            !TryGetNearbyPlayer(reference, identity, out PvPPlayerIdentity nextLeader)) return;
        clans.TransferLeadership(identity.PlayerId, nextLeader.PlayerId, out string error);
        clans.SyncFactionIdentities();
        if (!string.IsNullOrEmpty(error)) Debug.Log("SURVIVAK clan: " + error);
    }

    private bool TryGetNearbyPlayer(NetworkObjectReference reference, PvPPlayerIdentity actor,
        out PvPPlayerIdentity targetIdentity)
    {
        targetIdentity = null;
        if (!reference.TryGet(out NetworkObject target) || target == null || !target.IsSpawned ||
            target == NetworkObject || Vector3.Distance(transform.position, target.transform.position) > 5f)
            return false;
        NetworkPlayerAuthority targetAuthority = target.GetComponent<NetworkPlayerAuthority>();
        if (targetAuthority == null || targetAuthority.Health.Value <= 0f) return false;
        targetIdentity = target.GetComponent<PvPPlayerIdentity>();
        return targetIdentity != null && targetIdentity.PlayerId != actor.PlayerId;
    }
}
