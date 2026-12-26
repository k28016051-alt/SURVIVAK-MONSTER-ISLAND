using UnityEngine;

/// <summary>Базовые серверные проверки. Клиентские вызовы не являются доверенными.</summary>
public static class ServerAuthorityRules
{
    public static bool IsValidPlayerCount(int connectedPlayers, int configuredLimit)
    {
        return connectedPlayers >= 0 && configuredLimit >= 1 &&
               configuredLimit <= NetworkServerConfig.HardPlayerLimit &&
               connectedPlayers <= configuredLimit;
    }
    public static bool IsValidResourceChange(int requestedAmount, int currentAmount, int maximumAmount)
    {
        return requestedAmount >= 0 && currentAmount >= 0 && maximumAmount >= 0 &&
               currentAmount <= maximumAmount && requestedAmount <= maximumAmount - currentAmount;
    }
    public static bool IsValidInteractionDistance(Vector3 playerPosition, Vector3 targetPosition, float maxDistance)
    {
        return maxDistance > 0f &&
               (playerPosition - targetPosition).sqrMagnitude <= maxDistance * maxDistance;
    }
    public static bool IsValidDamage(float damage, float maximumAllowedDamage)
    {
        return damage > 0f && maximumAllowedDamage > 0f && damage <= maximumAllowedDamage;
    }
}