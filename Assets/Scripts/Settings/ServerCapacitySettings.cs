using UnityEngine;

[CreateAssetMenu(fileName="ServerCapacity",menuName="SURVIVAK/Настройки сервера")]
public class ServerCapacitySettings : ScriptableObject
{
    public const int DefaultMaxPlayers = 30;
    public const int HardMaxPlayers = 30;

    [Header("Вместимость сервера")]
    [SerializeField,Range(1,HardMaxPlayers)] private int maxPlayers=DefaultMaxPlayers;
    [SerializeField,Min(0)] private int reservedSlots;

    public int MaxPlayers => Mathf.Clamp(maxPlayers,1,HardMaxPlayers);
    public int ReservedSlots => Mathf.Clamp(reservedSlots,0,MaxPlayers-1);
    public int PublicSlots => MaxPlayers-ReservedSlots;

    private void OnValidate()
    {
        maxPlayers=Mathf.Clamp(maxPlayers,1,HardMaxPlayers);
        reservedSlots=Mathf.Clamp(reservedSlots,0,maxPlayers-1);
    }
}