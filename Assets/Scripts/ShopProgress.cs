using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Everything the shop remembers besides brewed formulas: the will, enchantments, customers and rare stock.</summary>
internal static class ShopProgress
{
    internal const string Will = "Shop.WillRead";
    internal const string WillPose = "Shop.WillPose";
    internal const string Mortar = "Shop.Enchantment.Mortar";
    internal const string Oven = "Shop.Enchantment.Oven";
    private const string RenownKey = "Shop.Renown";
    private const string StoryPrefix = "Shop.Story.";
    private const string StockPrefix = "Shop.Stock.";

    /// <summary>Raised when an enchantment, renown, a story or the rare stock changes.</summary>
    internal static event Action Changed;

    internal static bool Has(string key) => PlayerPrefs.GetInt(key) == 1;
    internal static bool HasSave
    {
        get
        {
            if (Has(Will) || Renown > 0) return true;
            foreach (Enchantment enchantment in EnchantmentCatalog.All)
                if (enchantment.IsApplied) return true;
            return false;
        }
    }

    internal static void Record(string key)
    {
        if (Has(key)) return;
        PlayerPrefs.SetInt(key, 1);
        Save();
    }

    /// <summary>One renown per customer served. It is a measure, never spent.</summary>
    internal static int Renown => PlayerPrefs.GetInt(RenownKey);
    internal static void AddRenown() => SetInt(RenownKey, Renown + 1);

    /// <summary>How many of a customer's story visits are finished.</summary>
    internal static int StoryStep(string customerId) => PlayerPrefs.GetInt(StoryPrefix + customerId);
    internal static void AdvanceStory(string customerId) => SetInt(StoryPrefix + customerId, StoryStep(customerId) + 1);

    /// <summary>A rare ingredient is known from the first time it is given, even while its stock is zero.</summary>
    internal static bool KnowsRare(string species) => PlayerPrefs.HasKey(StockPrefix + species);
    internal static int RareStock(string species) => PlayerPrefs.GetInt(StockPrefix + species);
    internal static void ChangeRareStock(string species, int amount) =>
        SetInt(StockPrefix + species, Mathf.Max(0, RareStock(species) + amount));

    /// <summary>Every key this save can hold, except the Potiondex, which keeps its own.</summary>
    internal static IEnumerable<string> SaveKeys => new[] { Will, WillPose, RenownKey }
        .Concat(EnchantmentCatalog.All.Select(enchantment => enchantment.Key))
        .Concat(CustomerStories.Load().customers.Select(story => StoryPrefix + story.id))
        .Concat(RareIngredients.All.Select(species => StockPrefix + species))
        .Concat(StationGuide.SaveKeys)
        .Concat(GhostTable.SaveKeys).Concat(UncleEnding.SaveKeys);

    internal static void Clear()
    {
        foreach (string key in SaveKeys) PlayerPrefs.DeleteKey(key);
        Save();
    }

    private static void SetInt(string key, int value)
    {
        PlayerPrefs.SetInt(key, value);
        Save();
    }

    private static void Save()
    {
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}
