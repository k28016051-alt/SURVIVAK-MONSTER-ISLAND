using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Локальный прототип кланов. Для настоящего онлайна данные должны храниться и проверяться сервером.
/// Все методы принимают стабильные playerId, которые выдаст будущая система аккаунтов.
/// </summary>
[DisallowMultipleComponent]
public class ClanSystem : MonoBehaviour
{
    public enum MemberRole { Member, Officer, Leader }

    [Serializable] public class Member
    {
        public string playerId;
        public string displayName;
        public MemberRole role;
    }

    [Serializable] public class Invitation
    {
        public string clanId;
        public string clanName;
        public string invitedPlayerId;
        public string invitedByPlayerId;
    }

    [Serializable] public class Clan
    {
        public string id;
        public string name;
        public string leaderPlayerId;
        public List<Member> members = new List<Member>();
        public List<Invitation> invitations = new List<Invitation>();
    }

    [Serializable] private class SaveData
    {
        public List<Clan> clans = new List<Clan>();
    }

    [SerializeField, Range(2, 30)] private int maxMembers = 8;
    [SerializeField] private bool syncLocalFactionIdentity = true;
    [SerializeField] private bool loadOnStart = true;
    private const string SaveKey = "SURVIVAK_CLANS_V1";
    private readonly List<Clan> clans = new List<Clan>();

    public IReadOnlyList<Clan> Clans => clans;

    private void Start()
    {
        if (loadOnStart) Load();
    }

    public bool CreateClan(string playerId, string displayName, string clanName, out string error)
    {
        error = string.Empty;
        playerId = Clean(playerId);
        clanName = Clean(clanName);
        if (playerId.Length == 0 || clanName.Length < 3 || clanName.Length > 20)
        { error = "Нужен playerId и название клана от 3 до 20 символов."; return false; }
        if (FindClanForPlayer(playerId) != null)
        { error = "Игрок уже состоит в клане."; return false; }
        foreach (Clan existing in clans)
            if (string.Equals(existing.name, clanName, StringComparison.OrdinalIgnoreCase))
            { error = "Это название клана уже занято."; return false; }

        Clan clan = new Clan
        {
            id = Guid.NewGuid().ToString("N"),
            name = clanName,
            leaderPlayerId = playerId
        };
        clan.members.Add(new Member { playerId = playerId, displayName = Clean(displayName), role = MemberRole.Leader });
        clans.Add(clan);
        Save();
        SyncFactionIdentities();
        return true;
    }

    public bool Invite(string inviterPlayerId, string invitedPlayerId, string invitedDisplayName, out string error)
    {
        error = string.Empty;
        Clan clan = FindClanForPlayer(Clean(inviterPlayerId));
        invitedPlayerId = Clean(invitedPlayerId);
        if (clan == null || invitedPlayerId.Length == 0)
        { error = "Клан или игрок не найден."; return false; }
        Member inviter = FindMember(clan, inviterPlayerId);
        if (inviter == null || inviter.role == MemberRole.Member)
        { error = "Приглашать могут глава и офицеры."; return false; }
        if (FindClanForPlayer(invitedPlayerId) != null)
        { error = "Игрок уже состоит в клане."; return false; }
        if (clan.members.Count >= maxMembers)
        { error = "В клане нет свободных мест."; return false; }
        foreach (Clan item in clans)
            item.invitations.RemoveAll(x => x.invitedPlayerId == invitedPlayerId);
        clan.invitations.Add(new Invitation
        {
            clanId = clan.id,
            clanName = clan.name,
            invitedPlayerId = invitedPlayerId,
            invitedByPlayerId = inviterPlayerId
        });
        Save();
        return true;
    }

    public bool AcceptInvite(string playerId, string clanId, string displayName, out string error)
    {
        error = string.Empty;
        playerId = Clean(playerId);
        if (FindClanForPlayer(playerId) != null)
        { error = "Сначала покиньте текущий клан."; return false; }
        Clan clan = FindClanById(clanId);
        if (clan == null)
        { error = "Клан больше не существует."; return false; }
        Invitation invite = clan.invitations.Find(x => x.invitedPlayerId == playerId);
        if (invite == null)
        { error = "Приглашение не найдено."; return false; }
        if (clan.members.Count >= maxMembers)
        { error = "В клане уже нет мест."; return false; }
        clan.invitations.Remove(invite);
        clan.members.Add(new Member { playerId = playerId, displayName = Clean(displayName), role = MemberRole.Member });
        Save();
        SyncFactionIdentities();
        return true;
    }

    public bool LeaveClan(string playerId, out string error)
    {
        error = string.Empty;
        Clan clan = FindClanForPlayer(Clean(playerId));
        if (clan == null) { error = "Вы не состоите в клане."; return false; }
        Member member = FindMember(clan, playerId);
        if (member.role == MemberRole.Leader && clan.members.Count > 1)
        { error = "Перед выходом глава должен передать лидерство."; return false; }
        clan.members.Remove(member);
        if (clan.members.Count == 0) clans.Remove(clan);
        Save();
        SyncFactionIdentities();
        return true;
    }

    public bool TransferLeadership(string leaderPlayerId, string newLeaderPlayerId, out string error)
    {
        error = string.Empty;
        Clan clan = FindClanForPlayer(Clean(leaderPlayerId));
        if (clan == null || clan.leaderPlayerId != leaderPlayerId)
        { error = "Передать лидерство может только глава."; return false; }
        Member oldLeader = FindMember(clan, leaderPlayerId);
        Member newLeader = FindMember(clan, newLeaderPlayerId);
        if (newLeader == null) { error = "Новый глава должен состоять в клане."; return false; }
        oldLeader.role = MemberRole.Officer;
        newLeader.role = MemberRole.Leader;
        clan.leaderPlayerId = newLeaderPlayerId;
        Save();
        SyncFactionIdentities();
        return true;
    }


    public bool Promote(string actorPlayerId, string targetPlayerId, out string error)
    {
        error = string.Empty;
        Clan clan = FindClanForPlayer(Clean(actorPlayerId));
        if (clan == null || clan.leaderPlayerId != actorPlayerId)
        { error = "Повышать до офицера может только глава клана."; return false; }
        Member target = FindMember(clan, targetPlayerId);
        if (target == null || target.role != MemberRole.Member)
        { error = "Игрок не найден или уже имеет роль офицера."; return false; }
        target.role = MemberRole.Officer;
        Save();
        return true;
    }

    public bool Kick(string actorPlayerId, string targetPlayerId, out string error)
    {
        error = string.Empty;
        Clan clan = FindClanForPlayer(Clean(actorPlayerId));
        if (clan == null) { error = "Клан не найден."; return false; }
        Member actor = FindMember(clan, actorPlayerId);
        Member target = FindMember(clan, targetPlayerId);
        if (actor == null || target == null || actor.role == MemberRole.Member ||
            target.role == MemberRole.Leader || (actor.role == MemberRole.Officer && target.role != MemberRole.Member))
        { error = "Недостаточно прав для исключения игрока."; return false; }
        clan.members.Remove(target);
        Save();
        SyncFactionIdentities();
        return true;
    }

    public Clan FindClanForPlayer(string playerId)
    {
        foreach (Clan clan in clans)
            if (FindMember(clan, playerId) != null) return clan;
        return null;
    }

    public string GetFactionId(string playerId)
    {
        Clan clan = FindClanForPlayer(Clean(playerId));
        return clan == null ? string.Empty : clan.id;
    }

    /// <summary>Обновляет factionId у уже загруженных локальных игроков. В онлайне это обязан делать сервер.</summary>
    public void SyncFactionIdentities()
    {
        if (!syncLocalFactionIdentity) return;
        PvPPlayerIdentity[] identities = FindObjectsByType<PvPPlayerIdentity>(FindObjectsSortMode.None);
        foreach (PvPPlayerIdentity identity in identities)
            if (identity != null) identity.SetFactionId(GetFactionId(identity.PlayerId));
    }

    private Clan FindClanById(string id) => clans.Find(x => x.id == id);
    private static Member FindMember(Clan clan, string playerId) =>
        clan == null ? null : clan.members.Find(x => x.playerId == playerId);
    private static string Clean(string value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();

    public void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(new SaveData { clans = clans }));
        PlayerPrefs.Save();
    }

    public void Load()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) return;
        try
        {
            SaveData data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
            clans.Clear();
            if (data != null && data.clans != null) clans.AddRange(data.clans);
            SyncFactionIdentities();
        }
        catch (Exception e) { Debug.LogWarning("SURVIVAK: ошибка загрузки кланов: " + e.Message); }
    }

    private void OnApplicationPause(bool paused) { if (paused) Save(); }
    private void OnApplicationQuit() { Save(); }
}
