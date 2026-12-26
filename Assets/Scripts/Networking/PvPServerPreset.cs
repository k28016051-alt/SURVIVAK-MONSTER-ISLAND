using UnityEngine;

/// <summary>
/// Рекомендуемый пресет правил SURVIVAK PvP. Это конфигурация для будущего dedicated server,
/// а не сетевой сервер и не защита от изменения значений на клиенте.
/// </summary>
[CreateAssetMenu(fileName = "SURVIVAK_PvP_Server_Preset", menuName = "SURVIVAK/PvP Server Preset")]
public class PvPServerPreset : ScriptableObject
{
    public const int HardPlayerLimit = 30;

    [Header("Сервер")]
    [SerializeField, Range(1, HardPlayerLimit)] private int maxPlayers = 30;
    [SerializeField, Range(10, 60)] private int tickRate = 30;
    [SerializeField, Min(0)] private int reservedAdminSlots = 1;
    [SerializeField] private bool pvpOnly = true;
    [SerializeField] private bool requireAuthentication = true;
    [SerializeField] private bool serverAuthoritative = true;

    [Header("PvP")]
    [SerializeField, Range(0.25f, 3f)] private float playerDamageMultiplier = 1f;
    [SerializeField, Range(0f, 1f)] private float deathResourceDropFraction = 1f;
    [SerializeField] private bool blockSameClanDamage = true;
    [SerializeField] private bool allowOfflineRaids = true;
    [SerializeField, Range(1, 30)] private int maxClanMembers = 8;

    [Header("Рейды (московское время)")]
    [SerializeField] private bool useRaidWindow = true;
    [SerializeField, Range(0, 23)] private int raidStartHour = 8;
    [SerializeField, Range(0, 23)] private int raidEndHour = 23;

    [Header("Античит и экономика")]
    [SerializeField] private bool validateMovementOnServer = true;
    [SerializeField] private bool validateDamageOnServer = true;
    [SerializeField] private bool validateInventoryOnServer = true;
    [SerializeField, Range(0.25f, 4f)] private float resourceGatherMultiplier = 1f;
    [SerializeField, Range(0.25f, 4f)] private float craftingSpeedMultiplier = 1f;

    public int MaxPlayers => Mathf.Clamp(maxPlayers, 1, HardPlayerLimit);
    public int TickRate => Mathf.Clamp(tickRate, 10, 60);
    public int ReservedAdminSlots => Mathf.Clamp(reservedAdminSlots, 0, MaxPlayers - 1);
    public int PublicSlots => MaxPlayers - ReservedAdminSlots;
    public bool PvpOnly => pvpOnly;
    public bool RequireAuthentication => requireAuthentication;
    public bool ServerAuthoritative => serverAuthoritative;
    public float PlayerDamageMultiplier => playerDamageMultiplier;
    public float DeathResourceDropFraction => deathResourceDropFraction;
    public bool BlockSameClanDamage => blockSameClanDamage;
    public bool AllowOfflineRaids => allowOfflineRaids;
    public int MaxClanMembers => maxClanMembers;
    public bool UseRaidWindow => useRaidWindow;
    public int RaidStartHour => raidStartHour;
    public int RaidEndHour => raidEndHour;
    public bool ValidateMovementOnServer => validateMovementOnServer;
    public bool ValidateDamageOnServer => validateDamageOnServer;
    public bool ValidateInventoryOnServer => validateInventoryOnServer;
    public float ResourceGatherMultiplier => resourceGatherMultiplier;
    public float CraftingSpeedMultiplier => craftingSpeedMultiplier;

    public bool IsRaidAllowed(int hour)
    {
        if (!useRaidWindow) return true;
        hour = ((hour % 24) + 24) % 24;
        if (raidStartHour == raidEndHour) return true;
        if (raidStartHour < raidEndHour)
            return hour >= raidStartHour && hour < raidEndHour;
        return hour >= raidStartHour || hour < raidEndHour;
    }

    private void OnValidate()
    {
        maxPlayers = Mathf.Clamp(maxPlayers, 1, HardPlayerLimit);
        tickRate = Mathf.Clamp(tickRate, 10, 60);
        reservedAdminSlots = Mathf.Clamp(reservedAdminSlots, 0, maxPlayers - 1);
        playerDamageMultiplier = Mathf.Clamp(playerDamageMultiplier, 0.25f, 3f);
        deathResourceDropFraction = Mathf.Clamp01(deathResourceDropFraction);
        maxClanMembers = Mathf.Clamp(maxClanMembers, 1, HardPlayerLimit);
        resourceGatherMultiplier = Mathf.Clamp(resourceGatherMultiplier, 0.25f, 4f);
        craftingSpeedMultiplier = Mathf.Clamp(craftingSpeedMultiplier, 0.25f, 4f);
    }
}
