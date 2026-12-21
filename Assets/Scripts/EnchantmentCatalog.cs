using System;
using System.Collections.Generic;

/// <summary>One permanent station upgrade. Renown opens it. Applying it is free.</summary>
public sealed class Enchantment
{
    public string Key, Name, Description, Section;
    /// <summary>The station whose picture stands for this enchantment.</summary>
    public string Station;
    public int Renown;
    /// <summary>The enchantment that has to be applied first, or null.</summary>
    public string After;
    public int Column, Row;

    public bool IsApplied => ShopProgress.Has(Key);
    /// <summary>An enchantment only means something once its station has been used, so it waits for that too.</summary>
    public bool CanApply => !IsApplied && ShopProgress.Renown >= Renown && (After == null || ShopProgress.Has(After)) && StationGuide.IsLearned(Station);

    public string Requirement => !StationGuide.IsLearned(Station)
        ? $"Use the {StationGuide.Find(Station)?.Name.ToLowerInvariant() ?? "station"} first."
        : After != null && !ShopProgress.Has(After)
        ? $"Apply {EnchantmentCatalog.Find(After).Name} first."
        : $"Serve {Renown - ShopProgress.Renown} more customer{(Renown - ShopProgress.Renown == 1 ? "" : "s")}.";
}

/// <summary>
/// Enchantments make a station faster, then let it do part of the work by itself. They never open formulas.
/// The story visits alone give twelve renown, so every requirement stays at twelve or below.
/// </summary>
public static class EnchantmentCatalog
{
    // Faster.
    public const string Mortar = ShopProgress.Mortar;
    public const string Oven = ShopProgress.Oven;
    public const string Tripod = "Shop.Enchantment.Tripod";
    public const string Needle = "Shop.Enchantment.Needle";
    public const string Extraction = "Shop.Enchantment.Extraction";
    public const string Garden = "Shop.Enchantment.Garden";
    public const string DryingBox = "Shop.Enchantment.DryingBox";
    public const string Pouring = "Shop.Enchantment.Pouring";
    // Automatic.
    public const string AutoMortar = "Shop.Enchantment.AutoMortar";
    public const string AutoOven = "Shop.Enchantment.AutoOven";
    public const string AutoNeedle = "Shop.Enchantment.AutoNeedle";
    public const string AutoHarvest = "Shop.Enchantment.AutoHarvest";
    public const string AutoTap = "Shop.Enchantment.AutoTap";

    private static readonly Enchantment[] Entries =
    {
        new Enchantment { Key = Mortar, Section = "Grinding", Station = "mortar", Name = "Nimble Pestle", Description = "Two fewer smashes per batch." },
        new Enchantment { Key = AutoMortar, Section = "Grinding", Station = "mortar", Name = "Tireless Pestle", Description = "Once the bowl is loaded the pestle grinds by itself. Step away and it keeps going.", Renown = 3, After = Mortar, Column = 1 },

        new Enchantment { Key = Pouring, Section = "Water", Station = "sink", Name = "Rushing Tap", Description = "The sink and the dispensers pour twice as fast.", Renown = 1 },
        new Enchantment { Key = AutoTap, Section = "Water", Station = "sink", Name = "Attentive Tap", Description = "The tap turns itself on when an empty cauldron locks into the sink.", Renown = 4, After = Pouring, Column = 1 },

        new Enchantment { Key = Garden, Section = "Garden", Station = "garden", Name = "Gentle Garden", Description = "Flowers regrow in half the time.", Renown = 2 },
        new Enchantment { Key = AutoHarvest, Section = "Garden", Station = "garden", Name = "Sweeping Harvest", Description = "Picking one flower picks every ripe flower.", Renown = 6, After = Garden, Column = 1 },
        new Enchantment { Key = DryingBox, Section = "Garden", Station = "drying", Name = "Quick Dry", Description = "The drying box works in half the time.", Renown = 5, After = Garden, Column = 1, Row = 1 },

        new Enchantment { Key = Oven, Section = "Fire", Station = "oven", Name = "Hot Oven", Description = "Batches cook in 25% less time." },
        new Enchantment { Key = AutoOven, Section = "Fire", Station = "oven", Name = "Watchful Oven", Description = "The oven passes a timing check by itself, three seconds into every batch.", Renown = 7, After = Oven, Column = 1 },
        new Enchantment { Key = Tripod, Section = "Fire", Station = "tripod", Name = "Eager Tripod", Description = "Cauldrons boil in half the time.", Renown = 5, After = Oven, Column = 1, Row = 1 },

        new Enchantment { Key = Needle, Section = "Essence", Station = "extractor", Name = "Guided Needle", Description = "The needle accepts three times the angle.", Renown = 1 },
        new Enchantment { Key = AutoNeedle, Section = "Essence", Station = "extractor", Name = "Seeking Needle", Description = "Fit a jar and a cauldron and the needle finds the marker by itself.", Renown = 9, After = Needle, Column = 1 },
        new Enchantment { Key = Extraction, Section = "Essence", Station = "extractor", Name = "Swift Extraction", Description = "Essence runs twice as fast.", Renown = 8, After = Needle, Column = 1, Row = 1 }
    };

    public static IReadOnlyList<Enchantment> All => Entries;

    public static Enchantment Find(string key) => Array.Find(Entries, enchantment => enchantment.Key == key);

    /// <summary>Returns the enchanted value of a station setting, or its authored value.</summary>
    public static float Tune(string key, float authored, float multiplier) =>
        ShopProgress.Has(key) ? authored * multiplier : authored;
}
