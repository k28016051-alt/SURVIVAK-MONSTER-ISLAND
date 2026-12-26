using UnityEngine;

/// <summary>
/// Локальная идентичность игрока для правил PvP.
/// Для союзников задайте одинаковый непустой factionId в инспекторе.
/// </summary>
public class PvPPlayerIdentity : MonoBehaviour
{
    [Header("PvP")]
    [SerializeField] private string playerId = "";
    [SerializeField] private string displayName = "Игрок";
    [SerializeField] private string factionId = "";
    [SerializeField] private bool friendlyFire;

    public string PlayerId => playerId;
    public string DisplayName => displayName;
    public string FactionId => factionId;

    private void Awake()
    {
        if (string.IsNullOrWhiteSpace(playerId))
            playerId = System.Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(displayName))
            displayName = gameObject.name;
    }

    public bool CanDamage(PvPPlayerIdentity target)
    {
        if (target == null || target == this || target.gameObject == gameObject)
            return false;

        if (friendlyFire) return true;

        return string.IsNullOrWhiteSpace(factionId) ||
            string.IsNullOrWhiteSpace(target.factionId) ||
            !string.Equals(factionId.Trim(), target.factionId.Trim(),
                System.StringComparison.OrdinalIgnoreCase);
    }

    public void Configure(string newPlayerId, string newDisplayName, string newFactionId)
    {
        playerId = string.IsNullOrWhiteSpace(newPlayerId)
            ? System.Guid.NewGuid().ToString("N") : newPlayerId.Trim();
        displayName = string.IsNullOrWhiteSpace(newDisplayName)
            ? "Игрок" : newDisplayName.Trim();
        factionId = string.IsNullOrWhiteSpace(newFactionId)
            ? "" : newFactionId.Trim();
    }
}
