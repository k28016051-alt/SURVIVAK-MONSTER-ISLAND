using UnityEngine;

/// <summary>Конфигурация будущего dedicated server; не создаёт сетевое соединение.</summary>
[CreateAssetMenu(fileName="NetworkServerConfig", menuName="SURVIVAK/Network Server Config")]
public class NetworkServerConfig : ScriptableObject
{
    public const int HardPlayerLimit = 30;
    [SerializeField, Range(1, HardPlayerLimit)] private int maxPlayers = 30;
    [SerializeField, Range(10, 60)] private int serverTickRate = 30;
    [SerializeField] private bool requireAuthentication = true;
    [SerializeField] private bool serverAuthoritative = true;
    [SerializeField] private string region = "eu";
    public int MaxPlayers => Mathf.Clamp(maxPlayers, 1, HardPlayerLimit);
    public int ServerTickRate => Mathf.Clamp(serverTickRate, 10, 60);
    public bool RequireAuthentication => requireAuthentication;
    public bool ServerAuthoritative => serverAuthoritative;
    public string Region => region;
    private void OnValidate()
    {
        maxPlayers = Mathf.Clamp(maxPlayers, 1, HardPlayerLimit);
        serverTickRate = Mathf.Clamp(serverTickRate, 10, 60);
        if (string.IsNullOrWhiteSpace(region)) region = "eu";
    }
}