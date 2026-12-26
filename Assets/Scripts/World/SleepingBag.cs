using UnityEngine;

public class SleepingBag : MonoBehaviour
{
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private bool showDebugMessage = true;

    private void Awake()
    {
        if (spawnPoint == null) spawnPoint = transform;
    }

    public void SetAsRespawnPoint(Health playerHealth)
    {
        if (playerHealth == null)
        {
            Debug.LogWarning("SURVIVAK: рядом со спальником не найден игрок с компонентом Health.");
            return;
        }

        playerHealth.SetRespawnPoint(spawnPoint);

        if (showDebugMessage)
            Debug.Log("SURVIVAK: точка возрождения установлена на спальнике '" + name + "'.");
    }

    public Transform GetSpawnPoint()
    {
        return spawnPoint != null ? spawnPoint : transform;
    }
}