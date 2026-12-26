using System;
using UnityEngine;

/// <summary>
/// Локальный прототип обмена ресурсами между двумя игроками.
/// Для сетевой игры все предложения, проверки расстояния и списания обязан выполнять сервер.
/// </summary>
[DisallowMultipleComponent]
public class PlayerTradeManager : MonoBehaviour
{
    [Serializable]
    public class TradeOffer
    {
        [Min(0)] public int wood;
        [Min(0)] public int stone;
        [Min(0)] public int fiber;
        [Min(0)] public int metal;
        [Min(0)] public int highQualityMetal;
        [Min(0)] public int scrap;

        public int Get(ResourceNode.ResourceType type)
        {
            switch (type)
            {
                case ResourceNode.ResourceType.Wood: return wood;
                case ResourceNode.ResourceType.Stone: return stone;
                case ResourceNode.ResourceType.Fiber: return fiber;
                case ResourceNode.ResourceType.Metal: return metal;
                case ResourceNode.ResourceType.HighQualityMetal: return highQualityMetal;
                case ResourceNode.ResourceType.Scrap: return scrap;
                default: return 0;
            }
        }

        public void Set(ResourceNode.ResourceType type, int amount)
        {
            amount = Mathf.Max(0, amount);
            switch (type)
            {
                case ResourceNode.ResourceType.Wood: wood = amount; break;
                case ResourceNode.ResourceType.Stone: stone = amount; break;
                case ResourceNode.ResourceType.Fiber: fiber = amount; break;
                case ResourceNode.ResourceType.Metal: metal = amount; break;
                case ResourceNode.ResourceType.HighQualityMetal: highQualityMetal = amount; break;
                case ResourceNode.ResourceType.Scrap: scrap = amount; break;
            }
        }
    }

    private static readonly ResourceNode.ResourceType[] ResourceTypes =
    {
        ResourceNode.ResourceType.Wood,
        ResourceNode.ResourceType.Stone,
        ResourceNode.ResourceType.Fiber,
        ResourceNode.ResourceType.Metal,
        ResourceNode.ResourceType.HighQualityMetal,
        ResourceNode.ResourceType.Scrap
    };

    [SerializeField, Min(1f)] private float maxTradeDistance = 5f;

    public string PlayerAId { get; private set; }
    public string PlayerBId { get; private set; }
    public TradeOffer OfferA { get; private set; } = new TradeOffer();
    public TradeOffer OfferB { get; private set; } = new TradeOffer();
    public bool IsOpen { get; private set; }
    public bool PlayerAConfirmed { get; private set; }
    public bool PlayerBConfirmed { get; private set; }
    public string LastMessage { get; private set; } = "Обмен не начат.";
    public event Action OnTradeChanged;

    private Inventory inventoryA;
    private Inventory inventoryB;
    private Transform playerATransform;
    private Transform playerBTransform;

    public bool OpenTrade(string playerAId, Inventory playerAInventory, Transform playerATransform,
        string playerBId, Inventory playerBInventory, Transform playerBTransform, out string error)
    {
        error = string.Empty;
        if (IsOpen) { error = "Сейчас уже идёт обмен."; return false; }
        if (string.IsNullOrWhiteSpace(playerAId) || string.IsNullOrWhiteSpace(playerBId) ||
            playerAId == playerBId || playerAInventory == null || playerBInventory == null ||
            playerATransform == null || playerBTransform == null)
        { error = "Не удалось определить обоих игроков и их инвентари."; return false; }
        if (!ArePlayersClose(playerATransform, playerBTransform))
        { error = "Игроки должны находиться рядом."; return false; }

        PlayerAId = playerAId;
        PlayerBId = playerBId;
        inventoryA = playerAInventory;
        inventoryB = playerBInventory;
        this.playerATransform = playerATransform;
        this.playerBTransform = playerBTransform;
        OfferA = new TradeOffer();
        OfferB = new TradeOffer();
        PlayerAConfirmed = false;
        PlayerBConfirmed = false;
        IsOpen = true;
        LastMessage = "Обмен открыт. Выставьте ресурсы.";
        OnTradeChanged?.Invoke();
        return true;
    }

    public bool SetOffer(string playerId, ResourceNode.ResourceType type, int amount, out string error)
    {
        error = string.Empty;
        if (!IsOpen) { error = "Обмен не открыт."; return false; }
        if (amount < 0) { error = "Количество не может быть отрицательным."; return false; }
        Inventory inventory = GetInventory(playerId);
        TradeOffer offer = GetOffer(playerId);
        if (inventory == null || offer == null) { error = "Игрок не участвует в обмене."; return false; }
        if (!inventory.Has(type, amount)) { error = "Недостаточно ресурсов для предложения."; return false; }

        offer.Set(type, amount);
        PlayerAConfirmed = false;
        PlayerBConfirmed = false;
        LastMessage = "Предложение изменено. Оба игрока должны подтвердить сделку заново.";
        OnTradeChanged?.Invoke();
        return true;
    }

    public bool Confirm(string playerId, out string error)
    {
        error = string.Empty;
        if (!IsOpen) { error = "Обмен не открыт."; return false; }
        if (!ArePlayersClose(playerATransform, playerBTransform))
        { error = "Обмен отменён: игроки отошли слишком далеко."; CancelTrade("Игроки разошлись."); return false; }
        if (playerId == PlayerAId) PlayerAConfirmed = true;
        else if (playerId == PlayerBId) PlayerBConfirmed = true;
        else { error = "Игрок не участвует в обмене."; return false; }

        if (PlayerAConfirmed && PlayerBConfirmed)
            return CompleteTrade(out error);

        LastMessage = "Ожидаем подтверждение второго игрока.";
        OnTradeChanged?.Invoke();
        return true;
    }

    private bool CompleteTrade(out string error)
    {
        error = string.Empty;
        if (!ArePlayersClose(playerATransform, playerBTransform))
        { error = "Игроки должны находиться рядом."; CancelTrade(error); return false; }
        if (!HasOffer(inventoryA, OfferA) || !HasOffer(inventoryB, OfferB))
        { error = "Ресурсы изменились. Сделка отменена."; CancelTrade(error); return false; }

        // Сначала проверяются оба инвентаря целиком, затем списываются обе стороны.
        SpendOffer(inventoryA, OfferA);
        SpendOffer(inventoryB, OfferB);
        AddOffer(inventoryA, OfferB);
        AddOffer(inventoryB, OfferA);

        IsOpen = false;
        LastMessage = "Обмен успешно завершён.";
        OnTradeChanged?.Invoke();
        ClearParticipants();
        return true;
    }

    private bool HasOffer(Inventory inventory, TradeOffer offer)
    {
        if (inventory == null || offer == null) return false;
        foreach (ResourceNode.ResourceType type in ResourceTypes)
            if (!inventory.Has(type, offer.Get(type))) return false;
        return true;
    }

    private void SpendOffer(Inventory inventory, TradeOffer offer)
    {
        foreach (ResourceNode.ResourceType type in ResourceTypes)
        {
            int amount = offer.Get(type);
            if (amount > 0) inventory.Spend(type, amount);
        }
    }

    private void AddOffer(Inventory inventory, TradeOffer offer)
    {
        foreach (ResourceNode.ResourceType type in ResourceTypes)
        {
            int amount = offer.Get(type);
            if (amount > 0) inventory.Add(type, amount);
        }
    }

    private Inventory GetInventory(string playerId)
    {
        if (playerId == PlayerAId) return inventoryA;
        if (playerId == PlayerBId) return inventoryB;
        return null;
    }

    private TradeOffer GetOffer(string playerId)
    {
        if (playerId == PlayerAId) return OfferA;
        if (playerId == PlayerBId) return OfferB;
        return null;
    }

    private bool ArePlayersClose(Transform a, Transform b)
    {
        return a != null && b != null &&
            (a.position - b.position).sqrMagnitude <= maxTradeDistance * maxTradeDistance;
    }

    public void CancelTrade(string reason = "Обмен отменён.")
    {
        if (!IsOpen) return;
        IsOpen = false;
        PlayerAConfirmed = false;
        PlayerBConfirmed = false;
        LastMessage = reason;
        OnTradeChanged?.Invoke();
        ClearParticipants();
    }

    private void ClearParticipants()
    {
        inventoryA = null;
        inventoryB = null;
        playerATransform = null;
        playerBTransform = null;
        PlayerAId = string.Empty;
        PlayerBId = string.Empty;
    }

    private void OnDisable()
    {
        if (IsOpen) CancelTrade("Обмен прерван.");
    }
}
