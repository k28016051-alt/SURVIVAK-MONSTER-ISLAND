using System;
using System.Collections.Generic;
using UnityEngine;

public enum SurvivakServerMode { PvE, PvP }

[Serializable]
public class SurvivakServerEntry
{
    public string id;
    public string serverName;
    public string region;
    public SurvivakServerMode mode;
    public int maxPlayers = 30;
    [TextArea] public string description;
    public string address;
    public ushort port;
    public bool enabled;

    public SurvivakServerEntry(string id, string name, string region,
        SurvivakServerMode mode, string description)
    {
        this.id = id;
        serverName = name;
        this.region = region;
        this.mode = mode;
        this.description = description;
        maxPlayers = 30;
        address = "";
        port = 0;
        enabled = false;
    }
}

/// <summary>Локальный каталог. Не имитирует онлайн, пинг или число игроков.</summary>
public class ServerBrowserManager : MonoBehaviour
{
    [SerializeField] private List<SurvivakServerEntry> servers = new List<SurvivakServerEntry>();
    [SerializeField] private string selectedServerId = "";

    public IReadOnlyList<SurvivakServerEntry> Servers => servers;
    public string SelectedServerId => selectedServerId;
    public event Action OnServersChanged;
    public event Action<SurvivakServerEntry> OnServerSelected;

    private void Awake()
    {
        if (servers == null || servers.Count == 0) CreateDefaultCatalog();
    }

    private void CreateDefaultCatalog()
    {
        servers = new List<SurvivakServerEntry>
        {
            new SurvivakServerEntry("pve-eu-01", "Остров — PvE #1", "Европа", SurvivakServerMode.PvE, "Совместное выживание. Игроки не наносят урон друг другу."),
            new SurvivakServerEntry("pve-eu-02", "Остров — PvE #2", "Европа", SurvivakServerMode.PvE, "Строительство, приручение и исследование острова."),
            new SurvivakServerEntry("pvp-eu-01", "Остров — PvP #1", "Европа", SurvivakServerMode.PvP, "Сражения между игроками и рейды по правилам сервера."),
            new SurvivakServerEntry("pvp-eu-02", "Остров — PvP #2", "Европа", SurvivakServerMode.PvP, "Жёсткое выживание и борьба за ресурсы.")
        };
    }

    public List<SurvivakServerEntry> GetServers(SurvivakServerMode? mode = null)
    {
        List<SurvivakServerEntry> result = new List<SurvivakServerEntry>();
        if (servers == null) return result;
        foreach (SurvivakServerEntry server in servers)
            if (server != null && (!mode.HasValue || server.mode == mode.Value)) result.Add(server);
        return result;
    }

    public bool SelectServer(string id)
    {
        SurvivakServerEntry server = FindServer(id);
        if (server == null) return false;
        selectedServerId = server.id;
        OnServerSelected?.Invoke(server);
        return true;
    }

    public SurvivakServerEntry FindServer(string id)
    {
        if (servers == null) return null;
        return servers.Find(s => s != null && s.id == id);
    }

    public bool CanConnect(SurvivakServerEntry server)
    {
        return server != null && server.enabled &&
            !string.IsNullOrWhiteSpace(server.address) && server.port > 0;
    }

    public void ConfigureServer(string id, string address, ushort port, bool enabled)
    {
        SurvivakServerEntry server = FindServer(id);
        if (server == null) return;
        server.address = address == null ? "" : address.Trim();
        server.port = port;
        server.enabled = enabled && !string.IsNullOrWhiteSpace(server.address) && port > 0;
        OnServersChanged?.Invoke();
    }
}
