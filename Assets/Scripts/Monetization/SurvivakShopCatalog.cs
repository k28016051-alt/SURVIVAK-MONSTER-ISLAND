using System;
using UnityEngine;

/// <summary>Каталог товаров. Цены в рублях — отображаемые ориентиры, не списание денег.</summary>
public class SurvivakShopCatalog : MonoBehaviour
{
    public enum ProductKind { Garland, Car, Helicopter, Quarry, PremiumTurret, FreeTurret }

    [Serializable]
    public class Product
    {
        public ProductKind kind;
        public string productId;
        public string displayName;
        [Min(0)] public int priceRubles;
        [TextArea] public string description;
        public bool consumable;
    }

    [SerializeField] private Product[] products =
    {
        new Product { kind = ProductKind.Garland, productId = "survivak_garland_50", displayName = "Гирлянда", priceRubles = 50, description = "Косметическое украшение базы." },
        new Product { kind = ProductKind.Car, productId = "survivak_car_500", displayName = "Машина", priceRubles = 500, description = "Наземный транспорт. Нужен prefab машины." },
        new Product { kind = ProductKind.Helicopter, productId = "survivak_helicopter_700", displayName = "Вертолёт на 2–3 места", priceRubles = 700, description = "Воздушный транспорт для группы. Нужен prefab с сетевой синхронизацией." },
        new Product { kind = ProductKind.Quarry, productId = "survivak_quarry_1400", displayName = "Карьер", priceRubles = 1400, description = "Добывает камень и металл, расходуя топливо." },
        new Product { kind = ProductKind.PremiumTurret, productId = "survivak_turret_premium_350", displayName = "Улучшенная турель", priceRubles = 350, description = "Более дальняя и мощная автоматическая защита." },
        new Product { kind = ProductKind.FreeTurret, productId = "survivak_turret_basic_free", displayName = "Обычная турель", priceRubles = 0, description = "Бесплатная базовая защита для всех игроков." }
    };

    public Product[] Products => products;

    public Product Find(string id)
    {
        if (string.IsNullOrEmpty(id) || products == null) return null;
        foreach (Product product in products)
            if (product != null && product.productId == id) return product;
        return null;
    }
}
