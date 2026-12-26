using UnityEngine;

/// <summary>Статистика PvP за текущую локальную сессию.</summary>
public class PvPPlayerStats : MonoBehaviour
{
    public int Kills { get; private set; }
    public int Deaths { get; private set; }
    public float KDR => Deaths == 0 ? Kills : (float)Kills / Deaths;

    public void RecordKill()
    {
        Kills++;
        Debug.Log("SURVIVAK PvP: убийства " + Kills + ", смерти " + Deaths);
    }

    public void RecordDeath()
    {
        Deaths++;
        Debug.Log("SURVIVAK PvP: убийства " + Kills + ", смерти " + Deaths);
    }
}
