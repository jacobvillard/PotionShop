using System;
using System.Collections.Generic;

/// <summary>One permanent shop upgrade. Renown and brewing open it. Applying it is free.</summary>
public sealed class Enchantment
{
    public string Key, Name, Description;
    public int Renown;
    /// <summary>A recipe that has to be brewed first, or null.</summary>
    public string Brewed;
    /// <summary>The Potiondex section this ward opens, or null for a station enchantment.</summary>
    public string Section;

    public bool IsApplied => ShopProgress.Has(Key);
    public bool CanApply => !IsApplied && ShopProgress.Renown >= Renown &&
        (Brewed == null || PotiondexProgress.HasBrewed(Brewed));

    public string Requirement => Brewed != null && !PotiondexProgress.HasBrewed(Brewed)
        ? $"Brew {Brewed}"
        : $"Renown {ShopProgress.Renown}/{Renown}";
}

/// <summary>
/// The spine of the game's progression. Serving customers raises renown, renown opens enchantments,
/// station enchantments make brewing smoother, and wards open whole Potiondex sections.
/// </summary>
public static class EnchantmentCatalog
{
    public const string Needle = "Shop.Enchantment.Needle";
    public const string Garden = "Shop.Enchantment.Garden";
    public const string SteadyHand = "Shop.Enchantment.SteadyHand";
    public const string DeepJars = "Shop.Enchantment.DeepJars";
    public const string DryingBox = "Shop.Enchantment.DryingBox";
    public const string Tripod = "Shop.Enchantment.Tripod";
    public const string Rack = "Shop.Enchantment.Rack";
    public const string Draughts = "Shop.Enchantment.Draughts";

    private static readonly Enchantment[] Entries =
    {
        new Enchantment { Key = ShopProgress.Mortar, Name = "Mortar", Description = "Two fewer smashes per batch." },
        new Enchantment { Key = ShopProgress.Oven, Name = "Oven", Description = "Batches cook in 25% less time." },
        new Enchantment { Key = Needle, Name = "Guided Needle", Description = "The extractor needle accepts three times the angle.", Renown = 1 },
        new Enchantment { Key = Garden, Name = "Gentle Garden", Description = "Flowers regrow in two thirds of the time.", Renown = 2 },
        new Enchantment { Key = SteadyHand, Name = "Steady Hand", Description = "Wider oven timing checks. Misses cost half.", Brewed = "Antidote" },
        new Enchantment { Key = DeepJars, Name = "Deep Jars", Description = "Each extraction uses half as much honey or milk.", Renown = 4 },
        new Enchantment { Key = DryingBox, Name = "Quick Dry", Description = "The drying box works 40% faster.", Renown = 5 },
        new Enchantment { Key = "Shop.Ward.Mirror", Name = "Mirror Ward", Description = "Opens Transformation in the Potiondex.", Renown = 6, Section = "Transformation" },
        new Enchantment { Key = "Shop.Ward.ThirdEye", Name = "Third Eye Ward", Description = "Opens Perception in the Potiondex.", Renown = 7, Section = "Perception" },
        new Enchantment { Key = Tripod, Name = "Eager Tripod", Description = "Cauldrons boil in five eighths of the time.", Renown = 7 },
        new Enchantment { Key = Rack, Name = "Bountiful Rack", Description = "Rare ingredients regrow twice as fast, up to eight.", Renown = 8 },
        new Enchantment { Key = "Shop.Ward.Leyline", Name = "Leyline Ward", Description = "Opens Elemental & Arcane in the Potiondex.", Renown = 9, Section = "Elemental & Arcane" },
        new Enchantment { Key = Draughts, Name = "Lasting Draughts", Description = "Potions you drink last 50% longer.", Renown = 10 },
        new Enchantment { Key = "Shop.Ward.Trickster", Name = "Trickster Ward", Description = "Opens Mischief & Utility in the Potiondex.", Renown = 11, Section = "Mischief & Utility" }
    };

    public static IReadOnlyList<Enchantment> All => Entries;

    public static Enchantment WardOver(string section) =>
        Array.Find(Entries, enchantment => enchantment.Section == section);

    public static bool IsSectionOpen(string section) => WardOver(section)?.IsApplied ?? true;

    /// <summary>Returns the enchanted value of a station setting, or its authored value.</summary>
    public static float Tune(string key, float authored, float multiplier) =>
        ShopProgress.Has(key) ? authored * multiplier : authored;
}
